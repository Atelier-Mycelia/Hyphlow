using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AtMycelia.Hyphlow.EditorExt
{
    internal static class PrefabEditing
    {
        /// <summary>
        /// Opens the prefab's contents, runs <paramref name="edit"/> on its root, and saves when it returns true.
        /// </summary>
        /// <remarks>
        /// Uses a private preview scene, not <see cref="PrefabUtility.LoadPrefabContents"/>: that one loads into
        /// the open scene's context, where components that spawn a singleton in Awake (Flexalon's manager, say)
        /// add a second root and make the load fail with "exactly 1 root GameObject".
        /// </remarks>
        public static void Edit(string path, Func<GameObject, bool> edit)
        {
            Scene previewScene = EditorSceneManager.NewPreviewScene();
            try
            {
                PrefabUtility.LoadPrefabContentsIntoPreviewScene(path, previewScene);
                // Unity names the loaded root after the asset; other roots were spawned by its components
                string rootName = Path.GetFileNameWithoutExtension(path);
                GameObject[] roots = previewScene.GetRootGameObjects();
                GameObject root = Array.Find(roots, r => r.name == rootName) ?? roots[0];
                if (!edit(root))
                {
                    return;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved)
                {
                    throw new InvalidOperationException($"Couldn't save prefab '{path}'.");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }
        }
    }
}
