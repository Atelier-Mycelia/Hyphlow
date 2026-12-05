using System;
using System.Collections;
using System.Collections.Generic;
using AtMycelia.EditorExt;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// CommonLib does the deduplicating (and tests it). These cover Hyphlow's types being
    /// opted in properly: duplicates get new ids, and originals keep theirs.
    /// </summary>
    public class UniqueIdAdoptionTests
    {
        private readonly List<GameObject> _toDestroy = new List<GameObject>();
        private Flowchart _original;
        private string _tempFolder;

        [SetUp]
        public void SetUp()
        {
            GameObject holder = new GameObject("UniqueIdAdoptionTests_Original");
            _toDestroy.Add(holder);
            _original = holder.AddComponent<Flowchart>();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _toDestroy.Count; i++)
            {
                if (_toDestroy[i] != null)
                {
                    UnityObj.DestroyImmediate(_toDestroy[i]);
                }
            }

            _toDestroy.Clear();
            _original = null;

            if (_tempFolder != null)
            {
                AssetDatabase.DeleteAsset(_tempFolder);
                _tempFolder = null;
            }

            FlowchartRegistry.EnsureInitialized(true);
        }

        private Flowchart DuplicateOriginal()
        {
            GameObject copy = UnityObj.Instantiate(_original.gameObject);
            _toDestroy.Add(copy);
            return copy.GetComponent<Flowchart>();
        }

        // Uniquely named, since Unity doesn't reliably recreate a folder that was just deleted
        private string TempPath(string fileName)
        {
            if (_tempFolder == null)
            {
                string folderName = $"_UniqueIdAdoptionTemp_{Guid.NewGuid():N}";
                AssetDatabase.CreateFolder("Assets", folderName);
                _tempFolder = $"Assets/{folderName}";
            }

            return $"{_tempFolder}/{fileName}";
        }

        [Test]
        public void FlowchartCopiedInScene_GetsNewUid_AndRegistryCatchesUp()
        {
            string originalUid = _original.UniqueId;
            Flowchart copy = DuplicateOriginal();
            Assert.AreEqual(originalUid, copy.UniqueId, "Precondition");

            UniqueIdSceneDeduplicator.Deduplicate(copy.gameObject);

            Assert.AreEqual(originalUid, _original.UniqueId);
            Assert.AreNotEqual(originalUid, copy.UniqueId);
            Assert.AreSame(_original, FlowchartRegistry.GetFChartWith(originalUid));
            Assert.AreSame(copy, FlowchartRegistry.GetFChartWith(copy.UniqueId));
        }

        [UnityTest]
        public IEnumerator CreatingCopyWithUndo_GetsNewUidOnceChangesArePublished()
        {
            // This is how duplicating or pasting in the Hierarchy reaches the deduplicator
            string originalUid = _original.UniqueId;
            Flowchart copy = DuplicateOriginal();
            Undo.RegisterCreatedObjectUndo(copy.gameObject, "Duplicate Flowchart (test)");

            const int maxFramesToWait = 10;
            for (int i = 0; i < maxFramesToWait && copy.UniqueId == originalUid; i++)
            {
                yield return null;
            }

            Assert.AreNotEqual(originalUid, copy.UniqueId);
            Assert.AreEqual(originalUid, _original.UniqueId);
        }

        [Test]
        public void DuplicatedPrefab_GetsNewFlowchartUid()
        {
            string originalPath = TempPath("Original.prefab");
            string copyPath = TempPath("Copy.prefab");
            PrefabUtility.SaveAsPrefabAsset(_original.gameObject, originalPath);
            string originalUid = LoadFlowchart(originalPath).UniqueId;

            Assert.IsTrue(AssetDatabase.CopyAsset(originalPath, copyPath));

            Assert.AreEqual(originalUid, LoadFlowchart(originalPath).UniqueId);
            Assert.AreNotEqual(originalUid, LoadFlowchart(copyPath).UniqueId);
        }

        private static Flowchart LoadFlowchart(string prefabPath)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<Flowchart>();
        }

        [Test]
        public void DuplicatedVariableSet_GetsNewUid()
        {
            string originalPath = TempPath("Original.asset");
            string copyPath = TempPath("Copy.asset");
            var set = ScriptableObject.CreateInstance<VariableSet>();
            AssetDatabase.CreateAsset(set, originalPath);
            set.Refresh();
            AssetDatabase.SaveAssets();
            string originalUid = set.UniqueId;
            Assert.IsFalse(string.IsNullOrEmpty(originalUid), "Precondition");

            Assert.IsTrue(AssetDatabase.CopyAsset(originalPath, copyPath));

            var original = AssetDatabase.LoadAssetAtPath<VariableSet>(originalPath);
            var copy = AssetDatabase.LoadAssetAtPath<VariableSet>(copyPath);
            Assert.AreEqual(originalUid, original.UniqueId);
            Assert.AreNotEqual(originalUid, copy.UniqueId);
        }
    }
}
