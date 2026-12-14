using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// Finds everything Hyphration can migrate: the project's scenes, its prefabs that hold
    /// a Flowchart, and its Variable Sets along with how many out-of-date variables each
    /// still holds.
    /// </summary>
    internal sealed class HyphrationLoader : ImmediateEntryLoader
    {
        protected override object Read()
        {
            return FindTargets();
        }

        internal static List<HyphrationTarget> FindTargets()
        {
            var found = new List<HyphrationTarget>();
            AddScenes(found);
            AddPrefabs(found);
            AddVariableSets(found);
            return found;
        }

        // Only the project's own, since packages are read-only. What needs migrating in them
        // isn't known until they're opened, which is too slow to do for every scene here.
        private static void AddScenes(List<HyphrationTarget> found)
        {
            string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                found.Add(new HyphrationTarget
                {
                    Kind = HyphrationTargetKind.Scene,
                    Path = path,
                    DisplayName = System.IO.Path.GetFileNameWithoutExtension(path)
                });
            }
        }

        // Only the project's own, as with scenes. The rest have nothing to migrate, so they'd
        // just crowd the list. A Flowchart in a nested prefab counts too, since an instance
        // can add overrides of its own to it.
        private static void AddPrefabs(List<HyphrationTarget> found)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                bool holdsFlowchart = prefab != null &&
                    prefab.GetComponentInChildren<Flowchart>(true) != null;
                if (!holdsFlowchart)
                {
                    continue;
                }

                found.Add(new HyphrationTarget
                {
                    Kind = HyphrationTargetKind.Prefab,
                    Path = path,
                    DisplayName = System.IO.Path.GetFileNameWithoutExtension(path)
                });
            }
        }

        private static void AddVariableSets(List<HyphrationTarget> found)
        {
            string[] guids = AssetDatabase.FindAssets($"t:{nameof(VariableSet)}");
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var set = AssetDatabase.LoadAssetAtPath<VariableSet>(path);
                if (set == null)
                {
                    continue;
                }

                found.Add(new HyphrationTarget
                {
                    Kind = HyphrationTargetKind.VariableSet,
                    Path = path,
                    DisplayName = set.name,
                    MigratableCount = HyphrationMigrators.CountMigratable(set)
                });
            }
        }
    }
}
