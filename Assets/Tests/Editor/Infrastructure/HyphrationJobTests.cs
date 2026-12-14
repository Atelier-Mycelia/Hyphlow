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
using UnityEngine.UIElements;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.Infrastructure
{
	/// <summary>
	/// Covers running a migration over several editor frames. Test runs don't tick the
	/// editor, so these step the job by hand.
	/// </summary>
	public class HyphrationJobTests
	{
		private string _tempFolder;
		private HyphrationJob _job;

		[SetUp]
		public void SetUp()
		{
			string folderName = "_HyphrationJobTemp_" + Guid.NewGuid().ToString("N").Substring(0, 8);
			_tempFolder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", folderName));
		}

		[TearDown]
		public void TearDown()
		{
			// Unlocks assembly reloads, should a test have left it running
			_job?.Cancel();
			AssetDatabase.DeleteAsset(_tempFolder);
		}

		[Test]
		public void EachStep_MigratesOneTarget()
		{
			string first = SaveSceneWithOldFloat("First");
			string second = SaveSceneWithOldFloat("Second");
			_job = new HyphrationJob(new[] { SceneTarget(first), SceneTarget(second) }, () => true);
			int finishedCount = 0;
			_job.Finished += () => finishedCount++;
			_job.Start(onEditorTicks: false);

			Assert.IsTrue(_job.Step(), "Gets ready (asks to save open scenes)");
			Assert.AreEqual(0, _job.DoneCount);
			Assert.AreEqual("First", _job.NextTarget.DisplayName);

			Assert.IsTrue(_job.Step());
			Assert.AreEqual(1, _job.DoneCount);
			Assert.IsTrue(IsMigrated(first));
			Assert.IsFalse(IsMigrated(second), "Only one target per step");

			Assert.IsFalse(_job.Step(), "That was the last one");
			Assert.AreEqual(2, _job.DoneCount);
			Assert.IsTrue(IsMigrated(second));
			Assert.IsFalse(_job.IsRunning);
			Assert.AreEqual(1, finishedCount);
		}

		[Test]
		public void Cancelling_StopsBeforeTheNextTarget()
		{
			string first = SaveSceneWithOldFloat("First");
			string second = SaveSceneWithOldFloat("Second");
			_job = new HyphrationJob(new[] { SceneTarget(first), SceneTarget(second) }, () => true);
			int finishedCount = 0;
			_job.Finished += () => finishedCount++;
			_job.Start(onEditorTicks: false);
			_job.Step();
			_job.Step();

			_job.Cancel();

			Assert.IsTrue(_job.WasCancelled);
			Assert.IsFalse(_job.IsRunning);
			Assert.AreEqual(1, finishedCount);
			Assert.AreEqual(1, _job.Log.Count, "What was done is still logged");
			Assert.IsTrue(IsMigrated(first), "What was done stays done");
			Assert.IsFalse(IsMigrated(second));
			Assert.IsFalse(_job.Step(), "Nothing more happens after cancelling");
		}

		[Test]
		public void RefusingToSaveOpenScenes_FinishesWithNothingDone()
		{
			string first = SaveSceneWithOldFloat("First");
			_job = new HyphrationJob(new[] { SceneTarget(first) }, () => false);
			_job.Start(onEditorTicks: false);

			Assert.IsFalse(_job.Step());

			Assert.IsFalse(_job.IsRunning);
			CollectionAssert.IsEmpty(_job.Log);
			Assert.IsFalse(IsMigrated(first));
		}

		[Test]
		public void Cancelling_WhileOverridesAreCarried_StopsOnceTheyAreKept()
		{
			string basePath = SaveBaseWithKeyHandler();
			string outerPath = SaveOuterOverridingKey(basePath, KeyCode.F);
			string scene = SaveSceneWithOldFloat("After");
			var targets = new[] { PrefabTarget(basePath), SceneTarget(scene) };
			_job = new HyphrationJob(targets, () => true, summary => true);
			_job.Start(onEditorTicks: false);

			for (int i = 0; i < 10 && _job.NextTarget?.Kind != HyphrationTargetKind.Prefab; i++)
			{
				_job.Step();
			}
			Assert.AreEqual(HyphrationTargetKind.Prefab, _job.NextTarget?.Kind,
				"Got to the prefab");

			_job.Cancel();
			Assert.IsTrue(_job.IsRunning, "Stopping before the override is kept would lose it");

			for (int i = 0; i < 10 && _job.Step(); i++)
			{
			}

			Assert.IsFalse(_job.IsRunning);
			Assert.IsTrue(_job.WasCancelled);
			Assert.AreEqual(1, _job.DoneCount, "Only the prefab was migrated");
			Assert.AreEqual(KeyCode.F, KeyCodeOf(outerPath), "The instance's override was kept");
			Assert.IsFalse(IsMigrated(scene), "Stopped before the scene");
		}

		private string SaveBaseWithKeyHandler()
		{
			var holder = new GameObject("Base");
			var flowchart = holder.AddComponent<Flowchart>();
			var block = (Block)flowchart.CreateBlock(Vector2.zero);
			var handler = holder.AddComponent<AtMycelia.Hyphlow.Legacy.KeyPressed>();
			block.EventHandler = handler;
			SetKeyCode(handler, KeyCode.Space);

			string path = $"{_tempFolder}/Base.prefab";
			PrefabUtility.SaveAsPrefabAsset(holder, path);
			UnityObj.DestroyImmediate(holder);
			return path;
		}

		private string SaveOuterOverridingKey(string basePath, KeyCode key)
		{
			var outer = new GameObject("Outer");
			var instance = (GameObject)PrefabUtility.InstantiatePrefab(
				AssetDatabase.LoadAssetAtPath<GameObject>(basePath), outer.transform);
			SetKeyCode(instance.GetComponent<AtMycelia.Hyphlow.Legacy.KeyPressed>(), key);

			string path = $"{_tempFolder}/Outer.prefab";
			PrefabUtility.SaveAsPrefabAsset(outer, path);
			UnityObj.DestroyImmediate(outer);
			return path;
		}

		private static void SetKeyCode(UnityObj handler, KeyCode key)
		{
			var serialized = new SerializedObject(handler);
			serialized.FindProperty("keyCode").intValue = (int)key;
			serialized.ApplyModifiedPropertiesWithoutUndo();
		}

		private static KeyCode KeyCodeOf(string outerPath)
		{
			Block block = AssetDatabase.LoadAssetAtPath<GameObject>(outerPath)
				.GetComponentInChildren<Block>(true);
			return (KeyCode)new SerializedObject(block).FindProperty("_hyphandler._keyCode").intValue;
		}

		private static HyphrationTarget PrefabTarget(string path)
		{
			return new HyphrationTarget
			{
				Kind = HyphrationTargetKind.Prefab,
				Path = path,
				DisplayName = Path.GetFileNameWithoutExtension(path)
			};
		}

		[Test]
		public void AFinishedRun_KeepsItsLogAsAFile()
		{
			string scene = SaveSceneWithOldFloat("Logged");
			string logFolder = Path.Combine("Temp", "HyphrationJobTests_" + Guid.NewGuid().ToString("N"));
			_job = new HyphrationJob(new[] { SceneTarget(scene) }, () => true) { LogFolder = logFolder };
			_job.Start(onEditorTicks: false);

			try
			{
				while (_job.Step()) { }

				Assert.IsTrue(File.Exists(_job.LogFilePath), "No log file was written");
				string text = File.ReadAllText(_job.LogFilePath);
				StringAssert.Contains("Scene: Logged", text);
				StringAssert.Contains(scene, text);
				StringAssert.Contains("rate", text);
				StringAssert.Contains("FloatMuscariable  →  NumberMuscariable", text);
			}
			finally
			{
				if (Directory.Exists(logFolder))
				{
					Directory.Delete(logFolder, true);
				}
			}
		}

		[Test]
		public void WithoutALogFolder_NoFileIsWritten()
		{
			string scene = SaveSceneWithOldFloat("Unlogged");
			_job = new HyphrationJob(new[] { SceneTarget(scene) }, () => true);
			_job.Start(onEditorTicks: false);

			while (_job.Step()) { }

			Assert.IsNull(_job.LogFilePath);
		}

		[Test]
		public void LogText_SaysWhyATargetFailed()
		{
			var failed = new HyphrationLogEntry
			{
				Kind = HyphrationTargetKind.Prefab,
				DisplayName = "Instance overrides",
				Path = "Assets/Some.prefab",
				Succeeded = false,
				FailureMessage = "It's open with unsaved changes."
			};

			string text = HyphrationLogText.Format(new[] { failed }, "Heading");

			StringAssert.Contains("Prefab: Instance overrides  (Failed", text);
			StringAssert.Contains("Failed: It's open with unsaved changes.", text);
		}

		[Test]
		public void Page_HasTheCopyLogButton()
		{
			var layout = Resources.Load<VisualTreeAsset>(
				"Editor/Uxml/Myceliarium/HyphrationSubwindow");

			Assert.IsNotNull(layout.CloneTree().Q<Button>("CopyLogButton"));
		}

		[Test]
		public void Page_HasTheProgressRow()
		{
			var layout = Resources.Load<VisualTreeAsset>(
				"Editor/Uxml/Myceliarium/HyphrationSubwindow");
			VisualElement page = layout.CloneTree();

			Assert.IsNotNull(page.Q("ProgressCard"));
			Assert.IsNotNull(page.Q<UnityEngine.UIElements.Label>("ProgressLabel"));
			Assert.IsNotNull(page.Q<ProgressBar>("ProgressBar"));
			Assert.IsNotNull(page.Q<Button>("CancelMigrationButton"));
			Assert.IsNotNull(page.Q("ActionCard"), "The card the row takes the place of");
		}

		private string SaveSceneWithOldFloat(string name)
		{
			var holder = new GameObject(name);
			var rate = new FloatMuscariable { Key = "rate" };
			rate.Init(0.5f);
			holder.AddComponent<Flowchart>().AddVariable(rate);

			string path = $"{_tempFolder}/{name}.unity";
			// A copy, since the test runner's own scene is untitled and has to stay that way
			Assert.IsTrue(EditorSceneManager.SaveScene(holder.scene, path, true));
			UnityObj.DestroyImmediate(holder);
			return path;
		}

		private static HyphrationTarget SceneTarget(string path)
		{
			return new HyphrationTarget
			{
				Kind = HyphrationTargetKind.Scene,
				Path = path,
				DisplayName = Path.GetFileNameWithoutExtension(path)
			};
		}

		// Read from disk, so it only counts once saved
		private static bool IsMigrated(string scenePath)
		{
			string text = File.ReadAllText(scenePath);
			return text.Contains("NumberMuscariable") && !text.Contains("FloatMuscariable");
		}
	}
}
