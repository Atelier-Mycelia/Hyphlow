using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.MyceliariumInt;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.Infrastructure
{
	/// <summary>
	/// Covers Hyphration migrating scenes as a whole: opening, saving and closing them.
	/// </summary>
	public class HyphrationSceneTargetTests
	{
		private const string Key = "speed";

		private string _tempFolder;
		private string _scenePath;

		[SetUp]
		public void SetUp()
		{
			string folderName = "_HyphrationSceneTargetTemp_" +
				Guid.NewGuid().ToString("N").Substring(0, 8);
			_tempFolder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", folderName));
			_scenePath = $"{_tempFolder}/Target.unity";
		}

		[TearDown]
		public void TearDown()
		{
			Scene scene = SceneManager.GetSceneByPath(_scenePath);
			if (scene.IsValid())
			{
				EditorSceneManager.CloseScene(scene, true);
			}

			AssetDatabase.DeleteAsset(_tempFolder);
		}

		[Test]
		public void SceneTarget_IsMigratedSavedAndClosed()
		{
			SaveFungusScene();

			HyphrationLogEntry entry = RunOnScene();

			Assert.IsTrue(entry.Succeeded, entry.FailureMessage);
			Assert.AreEqual(3, entry.MigratedCount, "The handler, the legacy variable, the float");
			Assert.IsFalse(SceneManager.GetSceneByPath(_scenePath).isLoaded,
				"A scene Hyphration opened should be closed again.");

			Scene saved = EditorSceneManager.OpenScene(_scenePath, OpenSceneMode.Additive);
			Flowchart flowchart = Array.Find(saved.GetRootGameObjects(), root => root.name == "Owner")
				.GetComponent<Flowchart>();
			Assert.IsNull(flowchart.GetComponent<AtMycelia.Hyphlow.Variable>(), "Legacy variable left");
			Assert.IsInstanceOf<NumberMuscariable>(flowchart.GetVariable(Key));
			Assert.IsInstanceOf<NumberMuscariable>(flowchart.GetVariable("rate"));
			Assert.IsInstanceOf<GameStarted>(flowchart.GetComponent<Block>().EventHandler);

			var duration = new SerializedObject(flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.Wait>())
				.FindProperty("_duration._backingVarRef");
			Assert.AreEqual(flowchart.GetVariable(Key).ItemId,
				duration.FindPropertyRelative("_itemId").intValue, "The link was lost.");
			Assert.AreSame(flowchart, duration.FindPropertyRelative("_owningSource").objectReferenceValue);
		}

		[Test]
		public void SceneWithNothingToMigrate_IsNotSaved()
		{
			var holder = new GameObject("UpToDate");
			holder.AddComponent<Flowchart>().AddNewVariableOfContentType(typeof(bool), "flag");
			SaveAsTarget(holder);
			string before = File.ReadAllText(_scenePath);

			HyphrationLogEntry entry = RunOnScene();

			Assert.IsTrue(entry.Succeeded, entry.FailureMessage);
			Assert.AreEqual(0, entry.MigratedCount);
			Assert.AreEqual(before, File.ReadAllText(_scenePath));
		}

		[Test]
		public void SceneAlreadyOpen_IsSavedAndLeftOpen()
		{
			SaveFungusScene();
			Scene open = EditorSceneManager.OpenScene(_scenePath, OpenSceneMode.Additive);

			HyphrationLogEntry entry = RunOnScene();

			Assert.IsTrue(entry.Succeeded, entry.FailureMessage);
			Assert.IsTrue(open.isLoaded, "The user had it open, so it should stay that way.");
			Assert.IsFalse(open.isDirty, "The migration should've been saved.");
			// Only legacy variable components save this
			StringAssert.DoesNotContain("_oldItemID", File.ReadAllText(_scenePath));
		}

		[Test]
		public void CancellingTheSavePrompt_MigratesNothing()
		{
			SaveFungusScene();
			string before = File.ReadAllText(_scenePath);

			var log = new List<HyphrationLogEntry>();
			RunToEnd(log, saveOpenScenes: () => false);

			CollectionAssert.IsEmpty(log);
			Assert.AreEqual(before, File.ReadAllText(_scenePath));
		}

		[Test]
		public void Loader_ListsTheProjectsScenes()
		{
			SaveAsTarget(new GameObject("Anything"));

			List<HyphrationTarget> found = HyphrationLoader.FindTargets();

			HyphrationTarget target = found.Find(t => t.Path == _scenePath);
			Assert.IsNotNull(target);
			Assert.AreEqual(HyphrationTargetKind.Scene, target.Kind);
			Assert.AreEqual("Target", target.DisplayName);
			Assert.IsFalse(target.CountIsKnown, "Scenes aren't opened just to be listed.");
		}

		// A Fungus-era variable linked through an old field, a Float that a Number now
		// replaces, and a legacy event handler
		private void SaveFungusScene()
		{
			var holder = new GameObject("Owner");
			var flowchart = holder.AddComponent<Flowchart>();
			var block = (Block)flowchart.CreateBlock(Vector2.zero);
			block.EventHandler = holder.AddComponent<AtMycelia.Hyphlow.Legacy.GameStarted>();

			var legacy = holder.AddComponent<FloatVariable>();
			legacy.Key = Key;
			legacy.Value = 2f;
			legacy.ItemId = AtMycelia.Hyphlow.Variable.InvalidID;
			var listed = (List<AtMycelia.Hyphlow.Variable>)typeof(Flowchart)
				.GetField("_legacyVariables", BindingFlags.Instance | BindingFlags.NonPublic)
				.GetValue(flowchart);
			listed.Add(legacy);

			var wait = holder.AddComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			var duration = (FloatData)typeof(AtMycelia.Hyphlow.Legacy.Wait)
				.GetField("_duration", BindingFlags.Instance | BindingFlags.NonPublic)
				.GetValue(wait);
			duration.floatRef = legacy;

			var rate = new FloatMuscariable { Key = "rate" };
			rate.Init(0.5f);
			flowchart.AddVariable(rate);

			SaveAsTarget(holder);
		}

		// A copy, since the test runner's own scene is untitled and has to stay that way
		private void SaveAsTarget(GameObject holder)
		{
			Assert.IsTrue(EditorSceneManager.SaveScene(holder.scene, _scenePath, true));
			UnityObj.DestroyImmediate(holder);
		}

		private HyphrationLogEntry RunOnScene()
		{
			var log = new List<HyphrationLogEntry>();
			RunToEnd(log);
			Assert.AreEqual(1, log.Count);
			return log[0];
		}

		private void RunToEnd(List<HyphrationLogEntry> log, Func<bool> saveOpenScenes = null)
		{
			var target = new HyphrationTarget
			{
				Kind = HyphrationTargetKind.Scene,
				Path = _scenePath,
				DisplayName = "Target"
			};

			var run = HyphrationRunner.Run(new[] { target }, log, saveOpenScenes ?? (() => true));
			while (run.MoveNext())
			{
			}
		}
	}
}
