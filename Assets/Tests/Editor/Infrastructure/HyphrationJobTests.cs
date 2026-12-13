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
