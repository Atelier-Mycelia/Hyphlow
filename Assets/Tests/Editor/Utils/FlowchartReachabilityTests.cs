using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using AtMycelia.Hyphlow;
using UnityObject = UnityEngine.Object;

namespace VScriptingTests.Utils
{
    /// <summary>
    /// What the Block and variable pickers may offer depends on where the user is editing.
    /// Flowcharts inside prefab assets that aren't open can't be referenced from a scene (the
    /// reference would point at the asset, not at anything live), so they must stay out.
    /// </summary>
    public sealed class FlowchartReachabilityTests
    {
        // Named afresh for every test. Recreating a folder at a path that was just deleted is
        // unreliable: AssetDatabase.IsValidFolder can still report it, or it can go missing.
        private string _tempFolderName;
        private string _tempFolder;
        private string _resourcesFolder;
        private string _assetPrefabPath;

        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private Flowchart _sceneFlowchart;
        private Flowchart _otherSceneFlowchart;

        [SetUp]
        public void SetUp()
        {
            _tempFolderName = "_FlowchartReachabilityTemp_" + System.Guid.NewGuid().ToString("N");
            _tempFolder = "Assets/" + _tempFolderName;
            // ^The registry only reads prefab assets that are under a Resources folder
            _resourcesFolder = _tempFolder + "/Resources";
            _assetPrefabPath = _resourcesFolder + "/AssetFlowchart.prefab";

            // Created in whatever scene is active, and destroyed again in TearDown. Not a scene of
            // its own, since adding one isn't allowed next to an unsaved untitled scene.
            _sceneFlowchart = CreateFlowchart("SceneFlowchart", "sceneVar");
            _otherSceneFlowchart = CreateFlowchart("OtherSceneFlowchart", "otherVar");
            CreatePrefabAssetFlowchart("AssetFlowchart", "assetVar");

            FlowchartRegistry.Recapture();
        }

        [TearDown]
        public void TearDown()
        {
            DeleteTempFolder();

            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityObject.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();

            FlowchartRegistry.Recapture();
            VariableRegistry.Rebuild();
        }

        // DeleteAsset occasionally leaves the emptied folder behind
        private void DeleteTempFolder()
        {
            AssetDatabase.DeleteAsset(_tempFolder);
            if (Directory.Exists(_tempFolder))
            {
                Directory.Delete(_tempFolder, true);
                File.Delete(_tempFolder + ".meta");
                AssetDatabase.Refresh();
            }
        }

        [Test]
        public void SetUp_RegistersThePrefabAssetFlowchart_SoTheOtherTestsMeanSomething()
        {
            Assert.That(NamesOf(FlowchartRegistry.GetAssetFlowcharts()), Does.Contain("AssetFlowchart"));
            Assert.That(NamesOf(FlowchartRegistry.GetFlowcharts()), Does.Contain("AssetFlowchart"),
                "The plain list is expected to hold prefab assets' Flowcharts too.");
        }

        [Test]
        public void FromASceneObject_OffersSceneFlowcharts_ButNotPrefabAssetOnes()
        {
            IReadOnlyList<Flowchart> reachable = FlowchartRegistry.GetFlowchartsReachableFrom(_sceneFlowchart);

            List<string> names = NamesOf(reachable);
            Assert.That(names, Does.Contain("SceneFlowchart"));
            Assert.That(names, Does.Contain("OtherSceneFlowchart"));
            Assert.That(names, Does.Not.Contain("AssetFlowchart"));
        }

        [Test]
        public void FromNothing_OffersSceneFlowcharts_ButNotPrefabAssetOnes()
        {
            IReadOnlyList<Flowchart> reachable = FlowchartRegistry.GetFlowchartsReachableFrom(null);

            List<string> names = NamesOf(reachable);
            Assert.That(names, Does.Contain("OtherSceneFlowchart"));
            Assert.That(names, Does.Not.Contain("AssetFlowchart"));
        }

        [Test]
        public void FromAPrefabAsset_OffersOnlyFlowchartsInThatAsset()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(_assetPrefabPath);
            Flowchart assetFlowchart = prefab.GetComponent<Flowchart>();

            IReadOnlyList<Flowchart> reachable = FlowchartRegistry.GetFlowchartsReachableFrom(assetFlowchart);

            Assert.That(NamesOf(reachable), Is.EqualTo(new List<string> { "AssetFlowchart" }));
        }

        [Test]
        public void VariablePicker_FromAScene_OffersOtherSceneVariables_ButNotPrefabAssetOnes()
        {
            VariableRegistry.Rebuild(_sceneFlowchart);

            var variables = VariableRegistry.Variables;
            string registered = string.Join(" | ", variables.Keys);
            Assert.That(variables.ContainsKey("[Others in Scene]/[OtherSceneFlowchart]/otherVar"), Is.True,
                $"Registered: {registered}");
            Assert.That(variables.ContainsKey("[Others in Scene]/[AssetFlowchart]/assetVar"), Is.False,
                $"Registered: {registered}");
        }

        private Flowchart CreateFlowchart(string flowchartName, string variableKey)
        {
            var flowchartObject = new GameObject(flowchartName);
            _createdObjects.Add(flowchartObject);

            var flowchart = flowchartObject.AddComponent<Flowchart>();
            var varManager = flowchartObject.GetComponent<VariableManagerComponent>();
            Muscariable variable = varManager.AddNewVariableOfContentType(typeof(float), variableKey);
            variable.Scope = AccessScope.Public;
            return flowchart;
        }

        private void CreatePrefabAssetFlowchart(string flowchartName, string variableKey)
        {
            AssetDatabase.CreateFolder("Assets", _tempFolderName);
            AssetDatabase.CreateFolder(_tempFolder, "Resources");

            Flowchart template = CreateFlowchart(flowchartName, variableKey);
            GameObject templateObject = template.gameObject;
            PrefabUtility.SaveAsPrefabAsset(templateObject, _assetPrefabPath);

            // Only the prefab asset should be left; the scene copy would be a scene Flowchart
            // with the same name
            _createdObjects.Remove(templateObject);
            UnityObject.DestroyImmediate(templateObject);
        }

        private static List<string> NamesOf(IReadOnlyList<Flowchart> flowcharts)
        {
            var names = new List<string>(flowcharts.Count);
            for (int i = 0; i < flowcharts.Count; i++)
            {
                names.Add(flowcharts[i].name);
            }

            return names;
        }
    }
}
