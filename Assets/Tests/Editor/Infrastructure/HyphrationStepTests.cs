using System.Collections.Generic;
using System.IO;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.MyceliariumInt;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.Infrastructure
{
    /// <summary>
    /// Covers Hyphration's priority-ordered steps and its prefab asset targets.
    /// </summary>
    public class HyphrationStepTests
    {
        private GameObject _fcHolder;
        private string _tempFolder;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("HyphrationStepTests_Flowchart");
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
        public void StepsRunInAscendingPriority_HandlersBeforeVariables()
        {
            IReadOnlyList<HyphrationStep> steps = HyphrationSteps.All;

            for (int i = 1; i < steps.Count; i++)
            {
                Assert.LessOrEqual(steps[i - 1].Priority, steps[i].Priority);
            }

            int handlers = IndexOf<HandlerHyphrationStep>(steps);
            int legacyVars = IndexOf<LegacyVariableHyphrationStep>(steps);
            int numbers = IndexOf<NumberHyphrationStep>(steps);
            int vectors = IndexOf<VectorHyphrationStep>(steps);
            Assert.Less(handlers, legacyVars);
            Assert.Less(legacyVars, numbers);
            Assert.Less(numbers, vectors);
        }

        private static int IndexOf<T>(IReadOnlyList<HyphrationStep> steps)
        {
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i] is T)
                {
                    return i;
                }
            }

            Assert.Fail($"No {typeof(T).Name} was discovered");
            return -1;
        }

        [Test]
        public void AllStepsTogether_ConvertHandlersAndVariables()
        {
            Block block = BuildBlockWithLegacyHandler(_fcHolder, out Flowchart flowchart);
            var legacyInt = _fcHolder.AddComponent<IntegerVariable>();
            legacyInt.Key = "Lives";
            legacyInt.Value = 3;

            var log = new List<LegacyVariableConverter.Migration>();
            int converted = HyphrationSteps.MigrateFlowchart(flowchart, recordUndo: false, log);

            Assert.AreEqual(2, converted, "Each item is reported once");
            Assert.IsInstanceOf<GameStarted>(block.EventHandler);
            Assert.IsInstanceOf<NumberMuscariable>(flowchart.GetVariable("Lives"));
            Assert.AreEqual(2, log.Count);
        }

        [Test]
        public void LegacyVariableStep_GoesStraightToTheFinalType_SoTheNumberStepHasNothingLeft()
        {
            BuildBlockWithLegacyHandler(_fcHolder, out Flowchart flowchart);
            var legacyInt = _fcHolder.AddComponent<IntegerVariable>();
            legacyInt.Key = "Lives";
            legacyInt.Value = 3;

            new LegacyVariableHyphrationStep().Migrate(flowchart, false,
                new List<LegacyVariableConverter.Migration>());
            var number = flowchart.GetVariable("Lives") as NumberMuscariable;
            Assert.IsNotNull(number);
            Assert.AreEqual(3d, number.Value);

            int leftForNumberStep = new NumberHyphrationStep().Migrate(flowchart, false,
                new List<LegacyVariableConverter.Migration>());
            Assert.AreEqual(0, leftForNumberStep);
        }

        [Test]
        public void PrefabTarget_IsMigratedAndSaved()
        {
            string guid = AssetDatabase.CreateFolder("Assets",
                "_HyphrationStepTemp_" + System.Guid.NewGuid().ToString("N").Substring(0, 8));
            _tempFolder = AssetDatabase.GUIDToAssetPath(guid);

            var holder = new GameObject("PrefabWithFlowchart");
            BuildBlockWithLegacyHandler(holder, out _);
            string path = $"{_tempFolder}/PrefabWithFlowchart.prefab";
            PrefabUtility.SaveAsPrefabAsset(holder, path);
            UnityObj.DestroyImmediate(holder);

            IReadOnlyList<HyphrationLogEntry> log = HyphrationRunner.Run(new[]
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

        [Test]
        public void Loader_ListsOnlyPrefabsThatHoldAFlowchart()
        {
            string guid = AssetDatabase.CreateFolder("Assets",
                "_HyphrationStepTemp_" + System.Guid.NewGuid().ToString("N").Substring(0, 8));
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
