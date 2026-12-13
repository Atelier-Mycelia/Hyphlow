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
            string path = SavePrefabWithLegacyHandler(withSavedBlockList: true);

            GameObject loaded = LoadFromDisk(path);

            Assert.AreSame(loaded.GetComponent<Block>(), loaded.GetComponent<EventHandler>().ParentBlock);
            AssertNotDirty(loaded);
        }

        [Test]
        public void LegacyHandlerLink_IsLeftAlone_EvenWhenTheBlockListWasSavedEmpty()
        {
            // Some sample prefabs were saved like this, and prefab assets never refill the list
            string path = SavePrefabWithLegacyHandler(withSavedBlockList: false);

            GameObject loaded = LoadFromDisk(path);

            AssertNotDirty(loaded);
        }

        private string SavePrefabWithLegacyHandler(bool withSavedBlockList)
        {
            string path = $"{_tempFolder}/WithHandler.prefab";
            var holder = new GameObject("WithHandler");
            var flowchart = holder.AddComponent<Flowchart>();
            var block = (Block)flowchart.CreateBlock(Vector2.zero);
            block.EventHandler = holder.AddComponent<AtMycelia.Hyphlow.Legacy.GameStarted>();
            if (!withSavedBlockList)
            {
                var manager = new SerializedObject(holder.GetComponent<BlockManagerComponent>());
                manager.FindProperty("_blockManager._legacyBlocks").arraySize = 0;
                manager.ApplyModifiedPropertiesWithoutUndo();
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
