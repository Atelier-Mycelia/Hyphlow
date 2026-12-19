using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.MyceliariumInt;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.Infrastructure
{
	/// <summary>
	/// A scene that Hyphration opens itself gets migrated before any delayCall can run, so
	/// links still held in legacy fields have to survive that. Each test saves a scene with
	/// such a link, reopens it and migrates right away.
	/// </summary>
	public class HyphrationSceneLinkTests
	{
		private const string Key = "speed";
		private const byte LegacyId = 7;

		private readonly List<GameObject> _holders = new List<GameObject>();
		private string _tempFolder;
		private Scene _reopened;

		[SetUp]
		public void SetUp()
		{
			string folderName = "_HyphrationSceneTemp_" + Guid.NewGuid().ToString("N").Substring(0, 8);
			string guid = AssetDatabase.CreateFolder("Assets", folderName);
			_tempFolder = AssetDatabase.GUIDToAssetPath(guid);
		}

		[TearDown]
		public void TearDown()
		{
			if (_reopened.IsValid() && _reopened.isLoaded)
			{
				EditorSceneManager.CloseScene(_reopened, true);
			}

			DestroyHolders();
			AssetDatabase.DeleteAsset(_tempFolder);
		}

		private void DestroyHolders()
		{
			foreach (GameObject holder in _holders)
			{
				if (holder != null)
				{
					UnityObj.DestroyImmediate(holder);
				}
			}

			_holders.Clear();
		}

		[Test]
		public void LinkWithinAFlowchart_Survives()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			AtMycelia.Hyphlow.Legacy.Wait wait = AddWaitUsing(flowchart, AddLegacyFloat(flowchart));

			Scene scene = SaveAndReopen();
			flowchart = FlowchartIn(scene, "Owner");
			wait = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			AssertNotMovedYet(wait, "_duration._backingVarRef");
			Migrate(flowchart);

			AssertLinked(wait, "_duration._backingVarRef", flowchart);
		}

		[Test]
		public void LinkToAnotherFlowchartsVariable_Survives()
		{
			Flowchart owner = NewFlowchart("Owner");
			Flowchart user = NewFlowchart("User");
			AddWaitUsing(user, AddLegacyFloat(owner));

			Scene scene = SaveAndReopen();
			owner = FlowchartIn(scene, "Owner");
			user = FlowchartIn(scene, "User");
			AtMycelia.Hyphlow.Legacy.Wait wait = user.GetComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			AssertNotMovedYet(wait, "_duration._backingVarRef");

			// The variable's own Flowchart first, which is the order that loses the link
			Migrate(owner, user);

			AssertLinked(wait, "_duration._backingVarRef", owner);
		}

		[Test]
		public void LinkOnAnInactiveObject_Survives()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			AddWaitUsing(flowchart, AddLegacyFloat(flowchart));
			flowchart.gameObject.SetActive(false);

			Scene scene = SaveAndReopen();
			flowchart = FlowchartIn(scene, "Owner");
			AtMycelia.Hyphlow.Legacy.Wait wait = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			AssertNotMovedYet(wait, "_duration._backingVarRef");

			Migrate(flowchart);

			AssertLinked(wait, "_duration._backingVarRef", flowchart);
		}

		// As Fungus-era data can be. Inactive, so that no Awake fills the gaps on load.
		[Test]
		public void LinkToAVariableWithNoSavedOwnerOrId_Survives()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			FloatVariable legacy = AddLegacyFloat(flowchart);
			AddWaitUsing(flowchart, legacy);
			flowchart.gameObject.SetActive(false);
			legacy.ItemId = AtMycelia.Hyphlow.Variable.InvalidID;
			SetField(legacy, "_owner", null);

			Scene scene = SaveAndReopen();
			flowchart = FlowchartIn(scene, "Owner");
			AtMycelia.Hyphlow.Legacy.Wait wait = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			AssertNotMovedYet(wait, "_duration._backingVarRef");

			Migrate(flowchart);

			AssertLinked(wait, "_duration._backingVarRef", flowchart);
		}

		[Test]
		public void LeftHandLinkOfAVariableAndDataPair_Survives()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			FloatVariable legacy = AddLegacyFloat(flowchart);
			var setVariable = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.SetVariable>();
			var pair = (AnyVariableAndDataPair)GetField(setVariable, "_anyVar");
			pair.variable = legacy;
			// So that OnEnable can't do the moving, leaving only deserialization to
			flowchart.gameObject.SetActive(false);

			Scene scene = SaveAndReopen();
			flowchart = FlowchartIn(scene, "Owner");
			setVariable = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.SetVariable>();

			Migrate(flowchart);

			AssertLinked(setVariable, "_anyVar._varRef", flowchart);
		}

		[Test]
		public void LinkInDataNestedInAVariableAndDataPair_Survives()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			FloatVariable legacy = AddLegacyFloat(flowchart);
			var setVariable = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.SetVariable>();
			var pair = (AnyVariableAndDataPair)GetField(setVariable, "_anyVar");
			SetField(pair.Data, "_data", new FloatData { floatRef = legacy });

			const string path = "_anyVar._data._data._backingVarRef";
			Scene scene = SaveAndReopen();
			flowchart = FlowchartIn(scene, "Owner");
			setVariable = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.SetVariable>();
			AssertNotMovedYet(setVariable, path);

			Migrate(flowchart);

			AssertLinked(setVariable, path, flowchart);
		}

		// The link has to still be there once the migrated scene is saved and loaded again,
		// including on a prefab instance, which only saves what it's told has changed
		[Test]
		public void LinkOverriddenOnAPrefabInstance_IsSaved()
		{
			var template = new GameObject("User");
			template.AddComponent<Flowchart>();
			template.AddComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			GameObject prefab = PrefabUtility.SaveAsPrefabAsset(template, $"{_tempFolder}/User.prefab");
			UnityObj.DestroyImmediate(template);

			Flowchart owner = NewFlowchart("Owner");
			FloatVariable legacy = AddLegacyFloat(owner);
			var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
			_holders.Add(instance);
			var wait = instance.GetComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			((FloatData)GetField(wait, "_duration")).floatRef = legacy;
			PrefabUtility.RecordPrefabInstancePropertyModifications(wait);

			Scene scene = SaveAndReopen();
			Migrate(FlowchartIn(scene, "Owner"), FlowchartIn(scene, "User"));
			Assert.IsTrue(EditorSceneManager.SaveScene(scene));
			scene = Reload(scene);

			wait = FlowchartIn(scene, "User").GetComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			AssertLinked(wait, "_duration._backingVarRef", FlowchartIn(scene, "Owner"));
		}

		[Test]
		public void LinkACommandMovesItself_OnAnInactiveObject_Survives()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			FloatVariable legacy = AddLegacyFloat(flowchart);
			var random = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.RandomFloat>();
			SetField(random, "_oldVariable", legacy);
			flowchart.gameObject.SetActive(false);

			Scene scene = SaveAndReopen();
			flowchart = FlowchartIn(scene, "Owner");
			random = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.RandomFloat>();
			AssertNotMovedYet(random, "_variable");

			Migrate(flowchart);

			AssertLinked(random, "_variable", flowchart);
		}

		[Test]
		public void ConditionLink_OnAnInactiveObject_Survives()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			FloatVariable legacy = AddLegacyFloat(flowchart);
			var condition = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.If>();
			SetField(condition, "variable", legacy);
			// Data from before there was a list of conditions has none saved
			((List<ConditionExpression>)GetField(condition, "_conditions")).Clear();
			flowchart.gameObject.SetActive(false);

			Scene scene = SaveAndReopen();
			flowchart = FlowchartIn(scene, "Owner");
			condition = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.If>();

			Migrate(flowchart);

			var conditions = (List<ConditionExpression>)GetField(condition, "_conditions");
			Assert.AreEqual(1, conditions.Count, "An empty condition would change what the If does.");
			AssertLinked(condition, "_conditions.Array.data[0]._anyVar._varRef", flowchart);
		}

		// This command reads the old data's link while loading, then drops the old data
		[Test]
		public void LinkACommandReadsOutOfOldData_Survives()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			var legacy = AddLegacy<Vector3Variable>(flowchart);
			var normalise = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.Vector3Normalise>();
			SetField(normalise, "_oldVecThreeOut", new Vector3Data { vector3Ref = legacy });

			Scene scene = SaveAndReopen();
			flowchart = FlowchartIn(scene, "Owner");
			normalise = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.Vector3Normalise>();

			Migrate(flowchart);

			AssertLinked<VectorMuscariable>(normalise, "_vecThreeOut", flowchart);
		}

		// The command is added first, so it loads before the variable has filled itself in
		[Test]
		public void LinkMovedWhileLoading_ToAVariableWithNoSavedId_Survives()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			var random = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.RandomFloat>();
			FloatVariable legacy = AddLegacyFloat(flowchart);
			SetField(random, "_oldVariable", legacy);
			legacy.ItemId = AtMycelia.Hyphlow.Variable.InvalidID;
			SetField(legacy, "_owner", null);

			Scene scene = SaveAndReopen();
			flowchart = FlowchartIn(scene, "Owner");
			random = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.RandomFloat>();

			Migrate(flowchart);

			AssertLinked(random, "_variable", flowchart);
		}

		[Test]
		public void CommandsOwnBackwardsCompatibility_KeepsCurrentSettings()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			var setCursor = flowchart.gameObject.AddComponent<SetMouseCursor>();
			var texture = new Texture2D(2, 2);
			string texturePath = $"{_tempFolder}/Cursor.asset";
			AssetDatabase.CreateAsset(texture, texturePath);
			SetField(setCursor, "_cursorTexture", new TextureData { textureVal = null });
			((TextureData)GetField(setCursor, "_cursorTexture")).LiteralValue = texture;
			flowchart.gameObject.SetActive(false);

			Scene scene = SaveAndReopen();
			flowchart = FlowchartIn(scene, "Owner");

			Migrate(flowchart);

			setCursor = flowchart.GetComponent<SetMouseCursor>();
			var data = (TextureData)GetField(setCursor, "_cursorTexture");
			Assert.IsTrue(data.LiteralValue != null, "The cursor texture was wiped.");
		}

		[Test]
		public void VariableACommandStillUsesDirectly_IsLeftInPlace_AndStaysLinked()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			FloatVariable used = AddLegacyFloat(flowchart);
			AddWaitUsing(flowchart, used);
			var parse = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.RuntimeTesting.LegacyDirectFloatUser>();
			SetField(parse, "output", used);
			var unused = AddLegacy<IntegerVariable>(flowchart);
			unused.Key = "lives";
			unused.ItemId = LegacyId + 1;

			Scene scene = SaveAndReopen();
			var entry = new HyphrationLogEntry();
			LogAssert.Expect(LogType.Warning, new Regex("LegacyDirectFloatUser"));
			HyphrationMigrators.Migrate(FlowchartIn(scene, "Owner"), entry);
			Assert.IsTrue(EditorSceneManager.SaveScene(scene));
			scene = Reload(scene);

			flowchart = FlowchartIn(scene, "Owner");
			var kept = flowchart.GetComponent<FloatVariable>();
			Assert.IsTrue(kept != null, "The variable that's in use was destroyed.");
			Assert.AreSame(kept, GetField(flowchart.GetComponent<AtMycelia.Hyphlow.RuntimeTesting.LegacyDirectFloatUser>(), "output"));
			var duration = (FloatData)GetField(flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.Wait>(), "_duration");
			Assert.AreSame(kept, duration.VarRef, "The link by ID should still find it.");
			Assert.IsInstanceOf<NumberMuscariable>(flowchart.GetVariable("lives"),
				"One that nothing uses directly is still migrated.");

			HyphrationMigration skipped = entry.Migrations.Find(migration => migration.WasSkipped);
			Assert.IsNotNull(skipped, "Leaving it should be reported.");
			Assert.AreEqual(Key, skipped.Key);
			StringAssert.Contains("LegacyDirectFloatUser", skipped.SkipReason);
		}

		// Opening a Fungus scene shouldn't drop links to variables that have no ID yet (Fungus
		// never saved one). They wait for Hyphration, which gives the IDs first.
		[Test]
		public void FungusLinks_AreLeftAloneWhenTheSceneOpens_ThenLinkedByHyphration()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			FloatVariable legacy = AddFungusFloat(flowchart);
			AddWaitUsing(flowchart, legacy);
			SetField(flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.RandomFloat>(), "_oldVariable", legacy);
			SetField(flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.If>(), "variable", legacy);
			var setVariable = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.SetVariable>();
			((AnyVariableAndDataPair)GetField(setVariable, "_anyVar")).variable = legacy;

			Scene scene = SaveAndReopen();
			DoTheMovesMadeOnOpening();

			flowchart = FlowchartIn(scene, "Owner");
			legacy = flowchart.GetComponent<FloatVariable>();
			var wait = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			var random = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.RandomFloat>();
			var condition = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.If>();
			setVariable = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.SetVariable>();
			Assert.AreEqual(AtMycelia.Hyphlow.Variable.InvalidID, legacy.ItemId,
				"Only Hyphration should give it an ID.");
			Assert.AreSame(legacy, ((FloatData)GetField(wait, "_duration")).floatRef);
			Assert.AreSame(legacy, GetField(random, "_oldVariable"));
			Assert.AreSame(legacy, GetField(condition, "variable"));
			Assert.AreSame(legacy, ((AnyVariableAndDataPair)GetField(setVariable, "_anyVar")).variable);

			Migrate(flowchart);

			AssertLinked(wait, "_duration._backingVarRef", flowchart);
			AssertLinked(random, "_variable", flowchart);
			AssertLinked(condition, "_conditions.Array.data[0]._anyVar._varRef", flowchart);
			AssertLinked(setVariable, "_anyVar._varRef", flowchart);
		}

		// Commands like this one read the old data and then drop it, so they have to wait too
		[Test]
		public void FungusLinkInOldData_IsKeptWhenTheSceneOpens_ThenLinkedByHyphration()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			var legacy = AddLegacy<Vector3Variable>(flowchart);
			legacy.ItemId = AtMycelia.Hyphlow.Variable.InvalidID;
			var normalise = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.Vector3Normalise>();
			SetField(normalise, "_oldVecThreeOut", new Vector3Data { vector3Ref = legacy });

			Scene scene = SaveAndReopen();
			DoTheMovesMadeOnOpening();

			flowchart = FlowchartIn(scene, "Owner");
			normalise = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.Vector3Normalise>();
			var oldData = (Vector3Data)GetField(normalise, "_oldVecThreeOut");
			Assert.IsNotNull(oldData, "The old data was dropped with its link still in it.");
			Assert.AreSame(flowchart.GetComponent<Vector3Variable>(), oldData.vector3Ref);

			Migrate(flowchart);

			AssertLinked<VectorMuscariable>(normalise, "_vecThreeOut", flowchart);
		}

		// Data saved by Hyphlow or Amanita has IDs, so it keeps being brought up to date as
		// it's opened
		[Test]
		public void LinksToVariablesWithIds_StillMoveWhenTheSceneOpens()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			AddWaitUsing(flowchart, AddLegacyFloat(flowchart));
			SetField(flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.RandomFloat>(), "_oldVariable",
				flowchart.GetComponent<FloatVariable>());

			Scene scene = SaveAndReopen();
			DoTheMovesMadeOnOpening();

			flowchart = FlowchartIn(scene, "Owner");
			var wait = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			var random = flowchart.GetComponent<AtMycelia.Hyphlow.Legacy.RandomFloat>();
			Assert.IsNull(((FloatData)GetField(wait, "_duration")).floatRef);
			Assert.IsTrue(GetField(random, "_oldVariable") as UnityObj == null);
			Assert.AreEqual(LegacyId, ReferencedId(wait, "_duration._backingVarRef"));
			Assert.AreEqual(LegacyId, ReferencedId(random, "_variable"));
		}

		// What the editor does on its next tick after opening a scene. Test runs don't
		// process delayCall, so it's done here directly.
		private static void DoTheMovesMadeOnOpening()
		{
			List<Exception> failures = LegacyLinkQueue.Flush();
			CollectionAssert.IsEmpty(failures);
		}

		[Test]
		public void OpeningASceneWithFungusVariables_GivesTheNoticeOnce()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			AddWaitUsing(flowchart, AddFungusFloat(flowchart));

			Scene scene = default;
			int onFirstOpening = CountNotices(() => scene = SaveAndReopen());
			int onSecondOpening = CountNotices(() => Reload(scene));

			Assert.AreEqual(1, onFirstOpening);
			Assert.AreEqual(0, onSecondOpening, "Once per session is enough.");
		}

		// Data saved by Hyphlow or Amanita works as it is, so there's nothing to point out
		[Test]
		public void OpeningASceneWhoseLegacyVariablesHaveIds_GivesNoNotice()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			AddWaitUsing(flowchart, AddLegacyFloat(flowchart));

			Assert.AreEqual(0, CountNotices(() => SaveAndReopen()));
		}

		[Test]
		public void MigratedScene_HasNothingLeftToPointOut()
		{
			Flowchart flowchart = NewFlowchart("Owner");
			AddWaitUsing(flowchart, AddFungusFloat(flowchart));
			Scene scene = default;
			CountNotices(() => scene = SaveAndReopen());

			Migrate(FlowchartIn(scene, "Owner"));

			CollectionAssert.IsEmpty(HyphrationNotice.FungusVariablesIn(scene));
		}

		private static int CountNotices(Action whileListening)
		{
			int count = 0;
			void Count(string message, string stackTrace, LogType type)
			{
				if (type == LogType.Warning && message.Contains("Fungus-era variable"))
				{
					count++;
				}
			}

			Application.logMessageReceived += Count;
			try
			{
				whileListening();
			}
			finally
			{
				Application.logMessageReceived -= Count;
			}

			return count;
		}

		private static FloatVariable AddFungusFloat(Flowchart flowchart)
		{
			FloatVariable legacy = AddLegacyFloat(flowchart);
			legacy.ItemId = AtMycelia.Hyphlow.Variable.InvalidID;
			SetField(legacy, "_owner", null);
			return legacy;
		}

		private static int ReferencedId(Component holder, string referencePath)
		{
			return new SerializedObject(holder).FindProperty($"{referencePath}._itemId").intValue;
		}

		private Scene Reload(Scene scene)
		{
			string path = scene.path;
			EditorSceneManager.CloseScene(scene, true);
			_reopened = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
			return _reopened;
		}

		private Flowchart NewFlowchart(string name)
		{
			var holder = new GameObject(name);
			_holders.Add(holder);
			return holder.AddComponent<Flowchart>();
		}

		private static FloatVariable AddLegacyFloat(Flowchart flowchart)
		{
			var legacy = AddLegacy<FloatVariable>(flowchart);
			legacy.Value = 2f;
			return legacy;
		}

		private static T AddLegacy<T>(Flowchart flowchart) where T : AtMycelia.Hyphlow.Variable
		{
			var legacy = flowchart.gameObject.AddComponent<T>();
			legacy.Key = Key;
			legacy.ItemId = LegacyId;

			// Saved scenes list their legacy variables on the Flowchart
			var listed = (List<AtMycelia.Hyphlow.Variable>)GetField(flowchart, "_legacyVariables");
			listed.Add(legacy);
			return legacy;
		}

		// Set directly, since going through a SerializedObject would raise the callbacks that
		// move the link
		private static AtMycelia.Hyphlow.Legacy.Wait AddWaitUsing(Flowchart flowchart, FloatVariable legacy)
		{
			var wait = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.Wait>();
			var duration = (FloatData)GetField(wait, "_duration");
			duration.floatRef = legacy;
			return wait;
		}

		private static object GetField(object target, string name)
		{
			return FieldOf(target, name).GetValue(target);
		}

		private static void SetField(object target, string name, object value)
		{
			FieldOf(target, name).SetValue(target, value);
		}

		private static FieldInfo FieldOf(object target, string name)
		{
			const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public |
				BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
			for (Type type = target.GetType(); type != null; type = type.BaseType)
			{
				FieldInfo field = type.GetField(name, flags);
				if (field != null)
				{
					return field;
				}
			}

			Assert.Fail($"{target.GetType().Name} has no field called '{name}'.");
			return null;
		}

		// A copy, since the test runner's own scene is untitled and has to stay that way
		private Scene SaveAndReopen()
		{
			string path = $"{_tempFolder}/Links.unity";
			Scene current = SceneManager.GetActiveScene();
			Assert.IsTrue(EditorSceneManager.SaveScene(current, path, true));
			DestroyHolders();

			_reopened = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
			return _reopened;
		}

		private static Flowchart FlowchartIn(Scene scene, string name)
		{
			GameObject root = Array.Find(scene.GetRootGameObjects(), found => found.name == name);
			Assert.IsNotNull(root, $"'{name}' wasn't saved.");
			return root.GetComponent<Flowchart>();
		}

		private static void Migrate(params Flowchart[] flowcharts)
		{
			HyphrationMigrators.Migrate(flowcharts, new HyphrationLogEntry());
		}

		// Without this, a test could pass without having tested anything
		private static void AssertNotMovedYet(Component holder, string referencePath)
		{
			SerializedProperty id = new SerializedObject(holder).FindProperty($"{referencePath}._itemId");
			Assert.IsNotNull(id, $"No reference at '{referencePath}'.");
			Assert.AreEqual(0, id.intValue, "The link should still only be in the legacy field.");
		}

		private static void AssertLinked(Component holder, string referencePath, Flowchart owner)
		{
			AssertLinked<NumberMuscariable>(holder, referencePath, owner);
		}

		private static void AssertLinked<TMigrated>(Component holder, string referencePath,
			Flowchart owner) where TMigrated : Muscariable
		{
			IVariable migrated = owner.GetVariable(Key);
			Assert.IsInstanceOf<TMigrated>(migrated, "The variable should've been migrated.");

			var serialized = new SerializedObject(holder);
			SerializedProperty id = serialized.FindProperty($"{referencePath}._itemId");
			SerializedProperty source = serialized.FindProperty($"{referencePath}._owningSource");
			Assert.AreNotEqual(0, id.intValue, "The link was lost: no variable ID.");
			Assert.AreEqual(migrated.ItemId, id.intValue);
			Assert.AreSame(owner, source.objectReferenceValue, "The link was lost: no owner.");
		}
	}
}
