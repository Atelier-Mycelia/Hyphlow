using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;
using LegacyEventHandler = AtMycelia.Hyphlow.EventHandler;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// Replaces the legacy (MonoBehaviour) event handlers on Blocks with their Hyphandler
    /// successors, carrying over their saved settings. Shared by the Hyphration Control Panel
    /// entry and anything else that migrates Flowcharts.
    ///
    /// Only handlers that pass the torch (see <see cref="IHandlerTorchPasser"/>) get converted.
    /// A user's own subclass of a legacy handler is never touched, since it may rely on things
    /// the successor doesn't have; it's reported as skipped instead.
    /// </summary>
    public static class LegacyHandlerConverter
    {
        private const string HyphandlerField = "_hyphandler";
        private const string LegacyHandlerField = "_legacyEventHandler";
        /// <summary>
        /// What <see cref="HyphrationMigration.Kind"/> says for these conversions.
        /// </summary>
        public const string MigrationKind = "Event handler on Block";

        /// <summary>
        /// Whether the handler is one that <see cref="MigrateFlowchart"/> knows how to convert.
        /// </summary>
        public static bool CanConvert(IEventHandler handler)
        {
            return handler is IHandlerTorchPasser passer && passer.HasTorchToPass;
        }

        /// <summary>
        /// How many Blocks <see cref="MigrateFlowchart"/> would convert.
        /// </summary>
        public static int CountMigratable(Flowchart flowchart)
        {
            return flowchart == null ?
                0 :
                CollectMigratable(flowchart, warn: false).Count;
        }

        /// <summary>
        /// Gives each Block of the Flowchart that has a convertible legacy handler its
        /// Hyphandler successor, and destroys the legacy component. Blocks whose handler is
        /// inherited from a prefab are left alone, since an instance or variant can't remove
        /// components that belong to the prefab; the prefab itself is where those get migrated. Returns how many Blocks
        /// were converted, and describes each one in <paramref name="migrations"/> if it's
        /// given. Run it before the variables are migrated, as handlers may refer to legacy Variable
        /// components, which that destroys.
        /// </summary>
        public static int MigrateFlowchart(Flowchart flowchart, bool recordUndo,
            List<HyphrationMigration> migrations = null)
        {
            if (flowchart == null)
            {
                return 0;
            }

            List<Block> blocks = CollectMigratable(flowchart, warn: true, migrations);
            for (int i = 0; i < blocks.Count; i++)
            {
                Block block = blocks[i];
                var legacy = (EventHandler)block.EventHandler;
                string fromType = legacy.GetType().Name;

                Type successorType = Convert(block, legacy, recordUndo);
                var newMigration = new HyphrationMigration
                {
                    Key = block.BlockName,
                    Kind = MigrationKind,
                    FromType = $"{fromType} (legacy)",
                    // ^Both usually share a short name, so say which is which
                    ToType = $"{successorType.Name} (Hyphandler)",
                    Source = flowchart.name
                };
                migrations?.Add(newMigration);
            }

            return blocks.Count;
        }

        // Returns the type of the successor the Block ends up with
        private static Type Convert(Block block, EventHandler legacy, bool recordUndo)
        {
            if (recordUndo)
            {
                Undo.SetCurrentGroupName("Migrate event handler");
            }

            var blockObject = new SerializedObject(block);

            // Made before anything changes, as it reads the legacy handler. Old values move
            // into their current fields first.
            legacy.UpgradeLegacyData();
            Hyphandler successor = legacy.PassTheTorch();

            blockObject.FindProperty(HyphandlerField).managedReferenceValue = successor;
            blockObject.FindProperty(LegacyHandlerField).objectReferenceValue = null;

            if (recordUndo)
            {
                blockObject.ApplyModifiedProperties();
                Undo.DestroyObjectImmediate(legacy);
            }
            else
            {
                blockObject.ApplyModifiedPropertiesWithoutUndo();
                UnityObj.DestroyImmediate(legacy);
            }

            EditorUtility.SetDirty(block);
            return successor.GetType();
        }

        private static List<Block> CollectMigratable(Flowchart flowchart, bool warn,
            List<HyphrationMigration> migrations = null)
        {
            var results = new List<Block>();
            Block[] found = flowchart.GetComponentsInChildren<Block>(true);
            for (int i = 0; i < found.Length; i++)
            {
                Block candidate = found[i];
                
                bool isLegacyOnThisFc = candidate != null &&
                    candidate.EventHandler is LegacyEventHandler &&
                    ReferenceEquals(candidate.ParentFlowchart, flowchart);
                if (!isLegacyOnThisFc)
                {
                    continue;
                }

                LegacyEventHandler legacy = (LegacyEventHandler)candidate.EventHandler;
                if (!CanConvert(legacy))
                {
                    if (warn)
                    {
                        LogSkipped(candidate, flowchart, legacy,
                            "It has no Hyphandler successor to pass the torch to", migrations);
                    }
                    continue;
                }

                // A handler the instance (or variant) added itself can be replaced right
                // there. One inherited from the prefab can't be removed by an instance, so
                // that has to be migrated in the prefab it comes from.
                if (PrefabUtility.IsPartOfPrefabInstance(candidate) &&
                    !PrefabUtility.IsAddedComponentOverride(legacy))
                {
                    if (warn)
                    {
                        UnityObj source = PrefabUtility.GetCorrespondingObjectFromSource(candidate);
                        string where = source != null ?
                            $"'{AssetDatabase.GetAssetPath(source)}'" :
                            "the prefab it comes from";
                        LogSkipped(candidate, flowchart, legacy,
                            $"Inherited, so it has to be migrated in {where}", migrations);
                    }
                    continue;
                }

                results.Add(candidate);
            }

            return results;
        }

        private static void LogSkipped(Block block, Flowchart flowchart, LegacyEventHandler legacy,
            string reason, List<HyphrationMigration> migrations)
        {
            string logMessage = $"Skipped the event handler of Block '{block.BlockName}' on " +
                $"'{flowchart.name}': {reason}.";
            Debug.LogWarning(logMessage, block);
            migrations?.Add(new HyphrationMigration
            {
                Key = block.BlockName,
                Kind = MigrationKind,
                FromType = $"{legacy.GetType().Name} (legacy)",
                Source = flowchart.name,
                SkipReason = reason
            });
        }
    }
}
