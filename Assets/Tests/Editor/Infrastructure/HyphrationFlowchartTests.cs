using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// Covers Hyphration's Flowchart migrators and its prefab asset targets.
    /// </summary>
    public class HyphrationFlowchartTests
    {
        private GameObject _fcHolder;
        private string _tempFolder;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("HyphrationFlowchartTests_Flowchart");
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
            if (_tempFolder != null)
            {
                AssetDatabase.DeleteAsset(_tempFolder);
                _tempFolder = null;
            }
        }

        private Block BuildBlockWithLegacyHandler(GameObject holder, out Flowchart flowchart)
        {
            flowchart = holder.AddComponent<Flowchart>();
            var block = flowchart.CreateBlock(Vector2.zero) as Block;
            block.BlockName = "TestBlock";
            block.EventHandler = holder.AddComponent<AtMycelia.Hyphlow.Legacy.GameStarted>();
            return block;
        }

        [Test]
        public void FlowchartMigrators_RunHandlersAndCommandsBeforeVariables()
        {
            var types = HyphrationMigrators.Of<IFlowchartMigrator>()
                .Select(migrator => migrator.GetType())
                .ToList();

            CollectionAssert.AreEqual(new[]
            {
                typeof(HandlerMigrator),
                typeof(CommandMigrator),
                typeof(LegacyVariableMigrator),
                typeof(NumberMigrator),
                typeof(VectorMigrator)
            }, types);
        }

        [Test]
        public void AllMigratorsTogether_ConvertHandlersAndVariables()
        {
            Block block = BuildBlockWithLegacyHandler(_fcHolder, out Flowchart flowchart);
            var legacyInt = _fcHolder.AddComponent<IntegerVariable>();
            legacyInt.Key = "Lives";
            legacyInt.Value = 3;

            var entry = new HyphrationLogEntry();
            HyphrationMigrators.Migrate(flowchart, entry);

            Assert.AreEqual(2, entry.MigratedCount, "Each item is reported once");
            Assert.IsInstanceOf<GameStarted>(block.EventHandler);
            Assert.IsInstanceOf<NumberMuscariable>(flowchart.GetVariable("Lives"));
            Assert.AreEqual(2, entry.Migrations.Count);
        }

        [Test]
        public void LegacyVariableMigrator_GoesStraightToTheFinalType_SoTheNumberMigratorHasNothingLeft()
        {
            BuildBlockWithLegacyHandler(_fcHolder, out Flowchart flowchart);
            var legacyInt = _fcHolder.AddComponent<IntegerVariable>();
            legacyInt.Key = "Lives";
            legacyInt.Value = 3;

            new LegacyVariableMigrator().Migrate(flowchart, new HyphrationLogEntry());
            var number = flowchart.GetVariable("Lives") as NumberMuscariable;
            Assert.IsNotNull(number);
            Assert.AreEqual(3d, number.Value);

            Assert.AreEqual(0, new NumberMigrator().CountMigratable(flowchart));
        }

        [Test]
        public void NestedFlowchart_KeepsItsLegacyVariables_WhenItsParentIsMigrated()
        {
            var parent = _fcHolder.AddComponent<Flowchart>();
            var childHolder = new GameObject("Child");
            childHolder.transform.SetParent(_fcHolder.transform);
            var child = childHolder.AddComponent<Flowchart>();
            var legacyInt = childHolder.AddComponent<IntegerVariable>();
            legacyInt.Key = "Lives";
            legacyInt.Value = 3;

            Assert.AreEqual(0, HyphrationMigrators.CountMigratable(parent));
            var fromParent = new HyphrationLogEntry();
            HyphrationMigrators.Migrate(parent, fromParent);

            Assert.AreEqual(0, fromParent.MigratedCount);
            Assert.IsNull(parent.GetVariable("Lives"));
            Assert.IsTrue(legacyInt != null, "The child's component is still there");

            var fromChild = new HyphrationLogEntry();
            HyphrationMigrators.Migrate(child, fromChild);

            Assert.AreEqual(1, fromChild.MigratedCount);
            Assert.IsInstanceOf<NumberMuscariable>(child.GetVariable("Lives"));
        }

        [Test]
        public void MigratedLegacyVariables_LeaveNoGapsInTheFlowchartsList()
        {
            var flowchart = _fcHolder.AddComponent<Flowchart>();
            var migrated = _fcHolder.AddComponent<IntegerVariable>();
            migrated.Key = "lives";
            var kept = _fcHolder.AddComponent<FloatVariable>();
            kept.Key = "rate";
            var parse = _fcHolder.AddComponent<AtMycelia.Hyphlow.RuntimeTesting.LegacyDirectFloatUser>();
            Override(parse, "output", property => property.objectReferenceValue = kept);
            Override(flowchart, "_legacyVariables", property =>
            {
                property.arraySize = 2;
                property.GetArrayElementAtIndex(0).objectReferenceValue = migrated;
                property.GetArrayElementAtIndex(1).objectReferenceValue = kept;
            });

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("LegacyDirectFloatUser"));
            HyphrationMigrators.Migrate(flowchart, new HyphrationLogEntry());

            SerializedProperty list = new SerializedObject(flowchart).FindProperty("_legacyVariables");
            Assert.AreEqual(1, list.arraySize, "The migrated one's entry should be gone");
            Assert.AreSame(kept, list.GetArrayElementAtIndex(0).objectReferenceValue,
                "The one still in use stays listed");
        }

        [Test]
        public void PrefabTarget_IsMigratedAndSaved()
        {
            string guid = AssetDatabase.CreateFolder("Assets",
                "_HyphrationFlowchartTemp_" + System.Guid.NewGuid().ToString("N").Substring(0, 8));
            _tempFolder = AssetDatabase.GUIDToAssetPath(guid);

            var holder = new GameObject("PrefabWithFlowchart");
            BuildBlockWithLegacyHandler(holder, out _);
            string path = $"{_tempFolder}/PrefabWithFlowchart.prefab";
            PrefabUtility.SaveAsPrefabAsset(holder, path);
            UnityObj.DestroyImmediate(holder);

            IReadOnlyList<HyphrationLogEntry> log = RunToEnd(new[]
            {
                new HyphrationTarget
                {
                    Kind = HyphrationTargetKind.Prefab,
                    Path = path,
                    DisplayName = "PrefabWithFlowchart"
                }
            });

            Assert.IsNotNull(log);
            Assert.IsTrue(log[0].Succeeded, log[0].FailureMessage);
            Assert.AreEqual(1, log[0].MigratedCount);

            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNull(saved.GetComponent<AtMycelia.Hyphlow.Legacy.GameStarted>());
            Block block = saved.GetComponentInChildren<Block>(true);
            Assert.IsInstanceOf<GameStarted>(block.EventHandler);
        }

        // Loading such a prefab repairs the link only in memory, leaving the saving to us
        [Test]
        public void PrefabTarget_WhoseBlockLostItsHandlerLink_StillGetsTheHandlerMigrated()
        {
            CreateTempFolder();
            var holder = new GameObject("LostLink");
            Block block = BuildBlockWithLegacyHandler(holder, out _);
            // As in some old prefabs: the handler still names its Block, but not the other way round
            Override(block, "_legacyEventHandler", property => property.objectReferenceValue = null);
            string path = $"{_tempFolder}/LostLink.prefab";
            PrefabUtility.SaveAsPrefabAsset(holder, path);
            UnityObj.DestroyImmediate(holder);

            RunOnPrefab(path);

            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNull(saved.GetComponent<AtMycelia.Hyphlow.Legacy.GameStarted>());
            Assert.IsInstanceOf<GameStarted>(saved.GetComponent<Block>().EventHandler);
        }

        [Test]
        public void PrefabTarget_KeepsWhatInstancesElsewhereOverride()
        {
            CreateTempFolder();
            string basePath = $"{_tempFolder}/Base.prefab";
            var holder = new GameObject("Base");
            var flowchart = holder.AddComponent<Flowchart>();
            AddKeyBlock(flowchart, "Key");
            AddKeyBlock(flowchart, "Off");
            AddKeyBlock(flowchart, "Untouched");
            flowchart.AddNewVariableOfContentType(typeof(float), "fireRate");
            ((FloatMuscariable)flowchart.Variables[0]).Init(0.4f);
            PrefabUtility.SaveAsPrefabAsset(holder, basePath);
            UnityObj.DestroyImmediate(holder);

            // An outer prefab holding an instance with overrides
            string outerPath = $"{_tempFolder}/Outer.prefab";
            var outer = new GameObject("Outer");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(basePath), outer.transform);
            var handlers = instance.GetComponents<AtMycelia.Hyphlow.Legacy.KeyPressed>();
            Override(handlers[0], "keyCode", property => property.intValue = (int)KeyCode.F);
            Override(handlers[1], "m_Enabled", property => property.boolValue = false);
            var manager = instance.GetComponent<VariableManagerComponent>();
            const string element = "_variableManager._muscariables.Array.data[0].";
            Override(manager, element + "_value", property => property.floatValue = 1.5f);
            Override(manager, element + "_startValue", property => property.floatValue = 1.5f);
            PrefabUtility.SaveAsPrefabAsset(outer, outerPath);
            UnityObj.DestroyImmediate(outer);

            string asked = null;
            IReadOnlyList<HyphrationLogEntry> log = RunToEnd(new[]
            {
                new HyphrationTarget
                {
                    Kind = HyphrationTargetKind.Prefab,
                    Path = basePath,
                    DisplayName = "Base"
                }
            }, summary =>
            {
                asked = summary;
                return true;
            });

            StringAssert.Contains(outerPath, asked);
            foreach (HyphrationLogEntry entry in log)
            {
                Assert.IsTrue(entry.Succeeded, entry.FailureMessage);
            }

            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(outerPath);
            Block[] blocks = saved.GetComponentsInChildren<Block>(true);
            Assert.AreEqual(KeyCode.F, KeyCodeOf(blocks[0]));
            Assert.IsFalse(((Hyphandler)blocks[1].EventHandler).IsActive);
            Assert.IsTrue(((Hyphandler)blocks[2].EventHandler).IsActive);
            Assert.AreEqual(KeyCode.Space, KeyCodeOf(blocks[2]));
            var number = (NumberMuscariable)saved.GetComponentInChildren<Flowchart>(true).Variables[0];
            Assert.AreEqual(1.5d, number.Value);

            var untouched = AssetDatabase.LoadAssetAtPath<GameObject>(basePath);
            Assert.AreEqual(KeyCode.Space,
                KeyCodeOf(untouched.GetComponentsInChildren<Block>(true)[0]));
        }

        private static void AddKeyBlock(Flowchart flowchart, string name)
        {
            var block = (Block)flowchart.CreateBlock(Vector2.zero);
            block.BlockName = name;
            var handler = flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.KeyPressed>();
            block.EventHandler = handler;
            Override(handler, "keyCode", property => property.intValue = (int)KeyCode.Space);
        }

        private static void Override(UnityObj target, string path,
            System.Action<SerializedProperty> set)
        {
            var serialized = new SerializedObject(target);
            set(serialized.FindProperty(path));
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static KeyCode KeyCodeOf(Block block)
        {
            var serialized = new SerializedObject(block);
            return (KeyCode)serialized.FindProperty("_hyphandler._keyCode").intValue;
        }

        [Test]
        public void CancellingTheOverridePrompt_ChangesNothing()
        {
            CreateTempFolder();
            string basePath = $"{_tempFolder}/Base.prefab";
            var holder = new GameObject("Base");
            AddKeyBlock(holder.AddComponent<Flowchart>(), "Key");
            PrefabUtility.SaveAsPrefabAsset(holder, basePath);
            UnityObj.DestroyImmediate(holder);

            var outer = new GameObject("Outer");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(basePath), outer.transform);
            Override(instance.GetComponent<AtMycelia.Hyphlow.Legacy.KeyPressed>(), "keyCode",
                property => property.intValue = (int)KeyCode.F);
            PrefabUtility.SaveAsPrefabAsset(outer, $"{_tempFolder}/Outer.prefab");
            UnityObj.DestroyImmediate(outer);

            IReadOnlyList<HyphrationLogEntry> log = RunToEnd(new[]
            {
                new HyphrationTarget
                {
                    Kind = HyphrationTargetKind.Prefab,
                    Path = basePath,
                    DisplayName = "Base"
                }
            }, summary => false);

            CollectionAssert.IsEmpty(log);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(basePath);
            Assert.IsNotNull(saved.GetComponent<AtMycelia.Hyphlow.Legacy.KeyPressed>());
        }

        [Test]
        public void PrefabTarget_KeepsWhatSceneInstancesOverride()
        {
            CreateTempFolder();
            string basePath = $"{_tempFolder}/Base.prefab";
            var holder = new GameObject("Base");
            var flowchart = holder.AddComponent<Flowchart>();
            var block = (Block)flowchart.CreateBlock(Vector2.zero);
            block.EventHandler = holder.AddComponent<AtMycelia.Hyphlow.Legacy.MessageReceived>();
            PrefabUtility.SaveAsPrefabAsset(holder, basePath);
            UnityObj.DestroyImmediate(holder);

            string scenePath = $"{_tempFolder}/UsesBase.unity";
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(basePath));
            instance.name = "SceneInstance";
            Override(instance.GetComponent<AtMycelia.Hyphlow.Legacy.MessageReceived>(),
                "_message._value", property => property.stringValue = "FromTheScene");
            // A copy, since the test runner's own scene is untitled and has to stay that way
            EditorSceneManager.SaveScene(instance.scene, scenePath, true);
            UnityObj.DestroyImmediate(instance);

            IReadOnlyList<HyphrationLogEntry> log = RunToEnd(new[]
            {
                new HyphrationTarget
                {
                    Kind = HyphrationTargetKind.Prefab,
                    Path = basePath,
                    DisplayName = "Base"
                }
            }, summary => true, saveOpenScenes: () => true);

            foreach (HyphrationLogEntry entry in log)
            {
                Assert.IsTrue(entry.Succeeded, entry.FailureMessage);
            }

            // Read back from disk, to be sure it was saved
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                Block saved = System.Array.Find(scene.GetRootGameObjects(),
                    root => root.name == "SceneInstance").GetComponent<Block>();
                var serialized = new SerializedObject(saved);
                Assert.AreEqual("FromTheScene",
                    serialized.FindProperty("_hyphandler._message._value").stringValue);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // Found in Match3RPG: enabling a Flowchart in the editor records its variables'
        // start values, so an inactive instance's copy came out different from its source's
        // and got their old, empty start values written back as overrides
        [Test]
        public void PrefabTarget_GivesAnInactiveInstanceNoStartValueOverrides()
        {
            CreateTempFolder();
            string basePath = $"{_tempFolder}/Base.prefab";
            var holder = new GameObject("Base");
            var flowchart = holder.AddComponent<Flowchart>();
            flowchart.AddVariable(new IntMuscariable { Key = "target" });
            flowchart.AddVariable(new StringMuscariable { Key = "text" });
            // As older Hyphlow versions saved them: a value, but no start value
            var serialized = new SerializedObject(holder.GetComponent<VariableManagerComponent>());
            serialized.FindProperty($"{VariableList}.Array.data[0]._value").intValue = 1500;
            serialized.FindProperty($"{VariableList}.Array.data[0]._startValue").intValue = 0;
            serialized.FindProperty($"{VariableList}.Array.data[1]._value").stringValue = "Won";
            serialized.FindProperty($"{VariableList}.Array.data[1]._startValue").stringValue = "";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(holder, basePath);
            UnityObj.DestroyImmediate(holder);

            // Made under an inactive parent, so that it's never enabled before being saved
            string scenePath = $"{_tempFolder}/UsesBase.unity";
            var inactiveParent = new GameObject("InactiveParent");
            inactiveParent.SetActive(false);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(basePath), inactiveParent.transform);
            instance.name = "SceneInstance";
            instance.SetActive(false);
            instance.transform.SetParent(null);
            UnityObj.DestroyImmediate(inactiveParent);
            EditorSceneManager.SaveScene(instance.scene, scenePath, true);
            UnityObj.DestroyImmediate(instance);
            StringAssert.DoesNotContain("_startValue", File.ReadAllText(scenePath),
                "The scene has to start out overriding no start value for this to test anything");

            RunOnPrefab(basePath);

            string sceneText = File.ReadAllText(scenePath);
            StringAssert.DoesNotContain("_startValue", sceneText,
                "The instance overrode none of its variables, so it shouldn't start to");
        }

        [Test]
        public void PrefabTarget_LeavesReferencesOutsideTheFlowchartsObjectAlone()
        {
            CreateTempFolder();
            string basePath = $"{_tempFolder}/Base.prefab";
            var holder = new GameObject("Base");
            var flowHolder = new GameObject("Flow");
            flowHolder.transform.SetParent(holder.transform);
            var target = new GameObject("Target").transform;
            target.SetParent(holder.transform);
            var flowchart = flowHolder.AddComponent<Flowchart>();
            AddKeyBlock(flowchart, "Key");
            flowchart.AddNewVariableOfContentType(typeof(Transform), "inherited");
            flowchart.AddNewVariableOfContentType(typeof(Transform), "overridden");
            var manager = flowHolder.GetComponent<VariableManagerComponent>();
            SetVariableTarget(manager, 0, target);
            SetVariableTarget(manager, 1, target);
            PrefabUtility.SaveAsPrefabAsset(holder, basePath);
            UnityObj.DestroyImmediate(holder);

            string scenePath = $"{_tempFolder}/UsesBase.unity";
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(basePath));
            instance.name = "SceneInstance";
            var elsewhere = new GameObject("Elsewhere");
            SetVariableTarget(instance.GetComponentInChildren<VariableManagerComponent>(), 1,
                elsewhere.transform);
            EditorSceneManager.SaveScene(instance.scene, scenePath, true);
            UnityObj.DestroyImmediate(instance);
            UnityObj.DestroyImmediate(elsewhere);

            RunOnPrefab(basePath);

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                GameObject saved = System.Array.Find(roots, root => root.name == "SceneInstance");
                var savedManager = saved.GetComponentInChildren<VariableManagerComponent>();
                Assert.AreSame(saved.transform.Find("Target"), VariableTarget(savedManager, 0));
                Assert.AreSame(
                    System.Array.Find(roots, root => root.name == "Elsewhere").transform,
                    VariableTarget(savedManager, 1));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void PrefabTarget_KeepsVariablesWhoseListSlotsAnInstanceOverrides()
        {
            CreateTempFolder();
            string basePath = $"{_tempFolder}/Base.prefab";
            var holder = new GameObject("Base");
            var flowchart = holder.AddComponent<Flowchart>();
            flowchart.AddNewVariableOfContentType(typeof(float), "speed");
            ((FloatMuscariable)flowchart.Variables[0]).Init(0.4f);
            PrefabUtility.SaveAsPrefabAsset(holder, basePath);
            UnityObj.DestroyImmediate(holder);

            var source = AssetDatabase.LoadAssetAtPath<GameObject>(basePath)
                .GetComponent<VariableManagerComponent>();
            const string slot = "_variableManager._muscariables.Array.data[0]";
            long id = new SerializedObject(source).FindProperty(slot).managedReferenceId;

            // A slot overridden with the prefab's own reference
            string outerPath = $"{_tempFolder}/Outer.prefab";
            var outer = new GameObject("Outer");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(basePath), outer.transform);
            var modifications = new List<PropertyModification>(
                PrefabUtility.GetPropertyModifications(instance))
            {
                new PropertyModification
                {
                    target = source,
                    propertyPath = slot,
                    value = id.ToString()
                }
            };
            PrefabUtility.SetPropertyModifications(instance, modifications.ToArray());
            PrefabUtility.SaveAsPrefabAsset(outer, outerPath);
            UnityObj.DestroyImmediate(outer);
            StringAssert.Contains(id.ToString(), File.ReadAllText(outerPath),
                "The override has to be there for this to test anything");

            RunOnPrefab(basePath);

            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(outerPath)
                .GetComponentInChildren<Flowchart>(true);
            var number = new SerializedObject(saved.GetComponent<VariableManagerComponent>())
                .FindProperty(slot).managedReferenceValue as NumberMuscariable;
            Assert.IsNotNull(number, "The slot points at a variable again");
            Assert.AreEqual(0.4d, number.Value, 0.0001d);
        }

        // Slot overrides go by position, so a reordered list has to be handled as a whole
        [Test]
        public void PrefabTarget_KeepsAnInstancesReorderedVariableList()
        {
            CreateTempFolder();
            string basePath = SaveBaseWithFloats("speed", "x", "y", "z");

            string scenePath = $"{_tempFolder}/UsesBase.unity";
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(basePath));
            instance.name = "SceneInstance";
            ReorderWithOwnVariable(instance);
            EditorSceneManager.SaveScene(instance.scene, scenePath, true);
            UnityObj.DestroyImmediate(instance);

            RunOnPrefab(basePath);

            var prefabList = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>(basePath)
                .GetComponent<VariableManagerComponent>()).FindProperty(VariableList);
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                var manager = System.Array.Find(scene.GetRootGameObjects(),
                        root => root.name == "SceneInstance")
                    .GetComponent<VariableManagerComponent>();
                var list = new SerializedObject(manager).FindProperty(VariableList);
                var found = new List<string>();
                for (int i = 0; i < list.arraySize; i++)
                {
                    var number = (NumberMuscariable)list.GetArrayElementAtIndex(i)
                        .managedReferenceValue;
                    found.Add($"{number.Key} {number.Value}");
                }

                CollectionAssert.AreEqual(new[] { "speed 1", "z 4", "own 10", "y 3" }, found);
                Assert.AreEqual(prefabList.GetArrayElementAtIndex(3).managedReferenceId,
                    list.GetArrayElementAtIndex(1).managedReferenceId,
                    "The prefab's variables are still inherited from it");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private const string VariableList = "_variableManager._muscariables";

        // Valued 1, 2, 3... in order
        private string SaveBaseWithFloats(params string[] keys)
        {
            string path = $"{_tempFolder}/Base.prefab";
            var holder = new GameObject("Base");
            var flowchart = holder.AddComponent<Flowchart>();
            for (int i = 0; i < keys.Length; i++)
            {
                flowchart.AddNewVariableOfContentType(typeof(float), keys[i]);
                ((FloatMuscariable)flowchart.Variables[i]).Init(i + 1);
            }
            PrefabUtility.SaveAsPrefabAsset(holder, path);
            UnityObj.DestroyImmediate(holder);
            return path;
        }

        // speed, x, y, z becomes speed, z, one of the instance's own, y
        private static void ReorderWithOwnVariable(GameObject instance)
        {
            var serialized = new SerializedObject(instance.GetComponent<VariableManagerComponent>());
            SerializedProperty list = serialized.FindProperty(VariableList);
            object y = list.GetArrayElementAtIndex(2).managedReferenceValue;
            object z = list.GetArrayElementAtIndex(3).managedReferenceValue;
            var own = new FloatMuscariable { Key = "own", ItemId = 20 };
            own.Init(10f);

            list.GetArrayElementAtIndex(1).managedReferenceValue = z;
            list.GetArrayElementAtIndex(2).managedReferenceValue = own;
            list.GetArrayElementAtIndex(3).managedReferenceValue = y;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void RunOnPrefab(string path)
        {
            IReadOnlyList<HyphrationLogEntry> log = RunToEnd(new[]
            {
                new HyphrationTarget
                {
                    Kind = HyphrationTargetKind.Prefab,
                    Path = path,
                    DisplayName = Path.GetFileNameWithoutExtension(path)
                }
            }, summary => true, saveOpenScenes: () => true);

            foreach (HyphrationLogEntry entry in log)
            {
                Assert.IsTrue(entry.Succeeded, entry.FailureMessage);
            }
        }

        private static void SetVariableTarget(VariableManagerComponent manager, int index,
            Transform target)
        {
            Override(manager, $"_variableManager._muscariables.Array.data[{index}]._value",
                property => property.objectReferenceValue = target);
        }

        private static UnityObj VariableTarget(VariableManagerComponent manager, int index)
        {
            return new SerializedObject(manager)
                .FindProperty($"_variableManager._muscariables.Array.data[{index}]._value")
                .objectReferenceValue;
        }

        [Test]
        public void Variant_GetsItsOwnLegacyHandlerConverted_AndNoLegacyOneLeft()
        {
            CreateTempFolder();
            string basePath = $"{_tempFolder}/Base.prefab";
            var holder = new GameObject("Base");
            var flowchart = holder.AddComponent<Flowchart>();
            ((Block)flowchart.CreateBlock(Vector2.zero)).BlockName = "Trigger";
            PrefabUtility.SaveAsPrefabAsset(holder, basePath);
            UnityObj.DestroyImmediate(holder);

            // Saving an instance as a new prefab makes a variant of the original
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(basePath));
            var added = instance.AddComponent<AtMycelia.Hyphlow.Legacy.GameStarted>();
            Override(instance.GetComponent<Block>(), "_legacyEventHandler",
                property => property.objectReferenceValue = added);
            string variantPath = $"{_tempFolder}/Variant.prefab";
            PrefabUtility.SaveAsPrefabAsset(instance, variantPath);
            UnityObj.DestroyImmediate(instance);

            IReadOnlyList<HyphrationLogEntry> log = RunToEnd(new[]
            {
                new HyphrationTarget
                {
                    Kind = HyphrationTargetKind.Prefab,
                    Path = variantPath,
                    DisplayName = "Variant"
                }
            });

            Assert.IsTrue(log[0].Succeeded, log[0].FailureMessage);
            Assert.AreEqual(1, log[0].MigratedCount);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(variantPath);
            Assert.IsNull(saved.GetComponent<AtMycelia.Hyphlow.Legacy.GameStarted>());
            Assert.IsInstanceOf<GameStarted>(saved.GetComponent<Block>().EventHandler);
        }

        [Test]
        public void HandlerInheritedFromAPrefab_IsReportedAsSkipped_NotAsMigrated()
        {
            CreateTempFolder();
            string basePath = $"{_tempFolder}/Base.prefab";
            var holder = new GameObject("Base");
            BuildBlockWithLegacyHandler(holder, out _);
            PrefabUtility.SaveAsPrefabAsset(holder, basePath);
            UnityObj.DestroyImmediate(holder);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(basePath));
            var log = new List<HyphrationMigration>();
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(
                "Skipped the event handler"));
            var fromInstance = new HyphrationLogEntry();
            new HandlerMigrator().Migrate(instance.GetComponent<Flowchart>(), fromInstance);
            log.AddRange(fromInstance.Migrations);
            UnityObj.DestroyImmediate(instance);

            Assert.AreEqual(0, fromInstance.MigratedCount);
            Assert.AreEqual(1, log.Count);
            Assert.IsTrue(log[0].WasSkipped);
            StringAssert.Contains("Base.prefab", log[0].SkipReason);

            var entry = new HyphrationLogEntry();
            entry.Migrations.AddRange(log);
            Assert.AreEqual(0, entry.MigratedCount);
            Assert.AreEqual(1, entry.SkippedCount);
        }

        [Test]
        public void VariablesInheritedFromAPrefab_AreLeftAloneOnItsInstances()
        {
            CreateTempFolder();
            string basePath = $"{_tempFolder}/Base.prefab";
            var holder = new GameObject("Base");
            var flowchart = holder.AddComponent<Flowchart>();
            flowchart.AddNewVariableOfContentType(typeof(float), "speed");
            PrefabUtility.SaveAsPrefabAsset(holder, basePath);
            UnityObj.DestroyImmediate(holder);

            // A variant, which makes everything in it an instance of the base
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(basePath));
            string variantPath = $"{_tempFolder}/Variant.prefab";
            PrefabUtility.SaveAsPrefabAsset(instance, variantPath);

            var ownFlowchart = instance.GetComponent<Flowchart>();
            var entry = new HyphrationLogEntry();
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(
                "Skipped 1 inherited variable"));
            Assert.AreEqual(0, HyphrationMigrators.CountMigratable(ownFlowchart),
                "Inherited variables aren't counted");
            HyphrationMigrators.Migrate(ownFlowchart, entry);
            List<HyphrationMigration> log = entry.Migrations;
            UnityObj.DestroyImmediate(instance);

            Assert.AreEqual(0, entry.MigratedCount);
            Assert.AreEqual(1, log.Count, "The skipped variable is reported once");
            Assert.IsTrue(log[0].WasSkipped);
            Assert.AreEqual("speed", log[0].Key);
            StringAssert.Contains("Base.prefab", log[0].SkipReason);
            var base0 = AssetDatabase.LoadAssetAtPath<GameObject>(basePath)
                .GetComponent<Flowchart>().Variables[0];
            Assert.IsInstanceOf<FloatMuscariable>(base0, "The prefab itself is untouched too");
        }

        [Test]
        public void SceneOpenWithUnsavedChanges_IsNotSaved()
        {
            CreateTempFolder();
            string scenePath = $"{_tempFolder}/Unsaved.unity";
            var holder = new GameObject("WithLegacy");
            BuildBlockWithLegacyHandler(holder, out _);
            EditorSceneManager.SaveScene(holder.scene, scenePath, true);
            UnityObj.DestroyImmediate(holder);

            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                EditorSceneManager.MarkSceneDirty(scene);
                LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("unsaved"));
                LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("unsaved"));

                IReadOnlyList<HyphrationLogEntry> log = RunToEnd(new[]
                {
                    new HyphrationTarget
                    {
                        Kind = HyphrationTargetKind.Scene,
                        Path = scenePath,
                        DisplayName = "Unsaved"
                    }
                }, saveOpenScenes: () => true);

                Assert.IsFalse(log[0].Succeeded);
                StringAssert.Contains("unsaved", log[0].FailureMessage);
                Assert.IsTrue(scene.isDirty, "The scene should have been left as it was");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // Both prompts say yes unless told otherwise, so no dialog pops up
        private static IReadOnlyList<HyphrationLogEntry> RunToEnd(
            IReadOnlyList<HyphrationTarget> targets,
            System.Func<string, bool> confirmOverrides = null,
            System.Func<bool> saveOpenScenes = null)
        {
            var log = new List<HyphrationLogEntry>();
            var run = HyphrationRunner.Run(targets, log, saveOpenScenes ?? (() => true),
                confirmOverrides ?? (_ => true));
            while (run.MoveNext())
            {
            }

            return log;
        }

        private void CreateTempFolder()
        {
            string guid = AssetDatabase.CreateFolder("Assets",
                "_HyphrationFlowchartTemp_" + System.Guid.NewGuid().ToString("N").Substring(0, 8));
            _tempFolder = AssetDatabase.GUIDToAssetPath(guid);
        }

        [Test]
        public void Loader_ListsOnlyPrefabsThatHoldAFlowchart()
        {
            string guid = AssetDatabase.CreateFolder("Assets",
                "_HyphrationFlowchartTemp_" + System.Guid.NewGuid().ToString("N").Substring(0, 8));
            _tempFolder = AssetDatabase.GUIDToAssetPath(guid);

            var withFlowchart = new GameObject("WithFlowchart");
            withFlowchart.AddComponent<Flowchart>();
            PrefabUtility.SaveAsPrefabAsset(withFlowchart, $"{_tempFolder}/WithFlowchart.prefab");
            UnityObj.DestroyImmediate(withFlowchart);
            var plain = new GameObject("Plain");
            PrefabUtility.SaveAsPrefabAsset(plain, $"{_tempFolder}/Plain.prefab");
            UnityObj.DestroyImmediate(plain);

            List<HyphrationTarget> found = HyphrationLoader.FindTargets();

            Assert.IsTrue(found.Exists(t => t.Kind == HyphrationTargetKind.Prefab &&
                t.Path == $"{_tempFolder}/WithFlowchart.prefab"));
            Assert.IsFalse(found.Exists(t => t.Path == $"{_tempFolder}/Plain.prefab"));
        }
    }
}
