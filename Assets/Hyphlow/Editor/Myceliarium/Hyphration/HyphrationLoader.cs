using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// Finds everything Hyphration can migrate: for now the project's scenes, and its
    /// Variable Sets along with how many out-of-date variables each still holds.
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
