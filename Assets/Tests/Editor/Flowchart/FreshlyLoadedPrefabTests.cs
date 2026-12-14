using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Loading a prefab mustn't leave it dirty. Saving a scene saves every dirty asset too,
    /// so a dirty one gets rewritten without anyone having changed it.
    /// </summary>
    public class FreshlyLoadedPrefabTests
    {
        private string _tempFolder;

        [SetUp]
        public void SetUp()
        {
            string folderName = "_FreshlyLoadedPrefabTemp_" + System.Guid.NewGuid().ToString("N").Substring(0, 8);
            AssetDatabase.CreateFolder("Assets", folderName);
            _tempFolder = $"Assets/{folderName}";
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(_tempFolder);
        }

        [Test]
        public void LegacyHandlerLink_IsLeftAlone_WhenThePrefabLoads()
        {
            string path = SaveFlowchartPrefab(withSavedBlockList: true);

            GameObject loaded = LoadFromDisk(path);

            Assert.AreSame(loaded.GetComponent<Block>(), loaded.GetComponent<EventHandler>().ParentBlock);
            AssertNotDirty(loaded);
        }

        [Test]
        public void LegacyHandlerLink_IsLeftAlone_EvenWhenTheBlockListWasSavedEmpty()
        {
            // Some sample prefabs were saved like this, and prefab assets never refill the list
            string path = SaveFlowchartPrefab(withSavedBlockList: false);

            GameObject loaded = LoadFromDisk(path);

            AssertNotDirty(loaded);
        }

        [Test]
        public void Variables_CanBeFoundByName_WhenThePrefabLoads()
        {
            string path = SaveFlowchartPrefab(withSavedBlockList: true);

            GameObject loaded = LoadFromDisk(path);

            Assert.IsNotNull(loaded.GetComponent<Flowchart>().GetVariable(VariableKey));
        }

        [Test]
        public void Blocks_CanBeFound_EvenWhenTheBlockListWasSavedEmpty()
        {
            string path = SaveFlowchartPrefab(withSavedBlockList: false);

            GameObject loaded = LoadFromDisk(path);

            var flowchart = loaded.GetComponent<Flowchart>();
            var block = loaded.GetComponent<Block>();
            // Before Blocks, whose getter refills an empty list itself and would hide the rest
            Assert.AreSame(block, flowchart.GetBlock(block.BlockName));
            Assert.AreSame(block, flowchart.GetBlock(block.ItemId));
            Assert.AreEqual(1, flowchart.Blocks.Count);
            Assert.IsFalse(EditorUtility.IsDirty(loaded.GetComponent<BlockManagerComponent>()),
                "Finding them shouldn't count as a change to save");
        }

        [Test]
        public void MissingHandlerLink_IsRepairedInMemory_WithoutMarkingThePrefabAsChanged()
        {
            // Like some old prefabs: the handler names its Block, but not the other way round.
            // Saving the repair is left to Hyphration.
            string path = SaveFlowchartPrefab(withSavedBlockList: false, withBlockLinkToHandler: false);

            GameObject loaded = LoadFromDisk(path);

            Assert.AreSame(loaded.GetComponent<EventHandler>(), loaded.GetComponent<Block>().EventHandler);
            AssertNotDirty(loaded);
        }

        private const string VariableKey = "speed";

        // A Flowchart with a variable, and a Block with a legacy handler
        private string SaveFlowchartPrefab(bool withSavedBlockList, bool withBlockLinkToHandler = true)
        {
            string path = $"{_tempFolder}/WithHandler.prefab";
            var holder = new GameObject("WithHandler");
            var flowchart = holder.AddComponent<Flowchart>();
            flowchart.AddNewVariable(VariableKey, 2f);
            var block = (Block)flowchart.CreateBlock(Vector2.zero);
            block.EventHandler = holder.AddComponent<AtMycelia.Hyphlow.Legacy.GameStarted>();
            if (!withSavedBlockList)
            {
                var manager = new SerializedObject(holder.GetComponent<BlockManagerComponent>());
                manager.FindProperty("_blockManager._legacyBlocks").arraySize = 0;
                manager.ApplyModifiedPropertiesWithoutUndo();
            }

            if (!withBlockLinkToHandler)
            {
                var serializedBlock = new SerializedObject(block);
                serializedBlock.FindProperty("_legacyEventHandler").objectReferenceValue = null;
                serializedBlock.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(holder, path);
            UnityObj.DestroyImmediate(holder);
            return path;
        }

        // The way it'd be loaded after a domain reload
        private static GameObject LoadFromDisk(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var loaded = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            RunPendingDelayCalls();
            return loaded;
        }

        private static void AssertNotDirty(GameObject loaded)
        {
            Assert.IsFalse(EditorUtility.IsDirty(loaded.GetComponent<Block>()), "The Block was marked dirty");
            Assert.IsFalse(EditorUtility.IsDirty(loaded.GetComponent<EventHandler>()),
                "The handler was marked dirty");
        }

        // delayCall doesn't fire in EditMode tests while the editor is unfocused, so flush it
        // the way Unity does
        private static void RunPendingDelayCalls()
        {
            EditorApplication.CallbackFunction pending = EditorApplication.delayCall;
            EditorApplication.delayCall = null;
            pending?.Invoke();
        }
    }
}
