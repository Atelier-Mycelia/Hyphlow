using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// Replaces the legacy (MonoBehaviour) Commands in Blocks with their Hyphommand successors,
    /// carrying over their saved settings, their place in the Block, indent and enabled state.
    ///
    /// Only Commands that pass the torch (see <see cref="PassesTorchToAttribute"/>) get converted. A
    /// user's own subclass of a legacy Command is never touched, since it may rely on things
    /// the successor doesn't have.
    ///
    /// The Commands that structure a Block's flow (If, Else If, Else, End, While, Loop Range,
    /// Break) only work with their own kind: an old If won't find a new End. So a Block's flow
    /// Commands are converted all together or not at all.
    /// </summary>
    public static class LegacyCommandConverter
    {
        /// <summary>
        /// What <see cref="HyphrationMigration.Kind"/> says for these conversions.
        /// </summary>
        public const string MigrationKind = "Command in Block";

        private const string LegacyListField = "_legacyCommandList";
        private const string HyphommandsField = "_hyphommands";
        private const string SlotsField = "_hyphommandSlots";

        private sealed class Conversion
        {
            public Type Hyphommand;
        }

        // Only a Command that passes the torch has a successor (see PassesTorchToAttribute)
        private static Conversion ConversionFor(Command legacy)
        {
            if (legacy.HasTorchToPass)
            {
                var attribute = (PassesTorchToAttribute)Attribute.GetCustomAttribute(
                    legacy.GetType(), typeof(PassesTorchToAttribute), inherit: false);
                return new Conversion { Hyphommand = attribute.Successor };
            }

            return null;
        }

        /// <summary>
        /// How many Commands <see cref="MigrateFlowchart"/> would convert.
        /// </summary>
        public static int CountMigratable(Flowchart flowchart)
        {
            return flowchart == null ?
                0 :
                CollectMigratable(flowchart, warn: false).Count;
        }

        /// <summary>
        /// Gives each Command of the Flowchart's Blocks that has a Hyphommand successor that
        /// successor, in the same place, and destroys the legacy component. Commands inherited
        /// from a prefab are left alone, since an instance or variant can't remove components
        /// that belong to the prefab; the prefab itself is where those get migrated. The same
        /// goes for the flow Commands of a Block when any of them can't be converted. Returns how
        /// many Commands were converted, and describes each one in
        /// <paramref name="migrations"/> if it's given. Run it before the variables are
        /// migrated, as Commands may refer to legacy Variable components, which that destroys.
        /// </summary>
        public static int MigrateFlowchart(Flowchart flowchart, bool recordUndo,
            List<HyphrationMigration> migrations = null)
        {
            if (flowchart == null)
            {
                return 0;
            }

            List<Planned> planned = CollectMigratable(flowchart, warn: true, migrations);
            // Old values (Jump's Label, plain settings of inactive Commands) move into their
            // current fields before anything is converted, as converting destroys Commands
            // that others may read
            foreach (Planned plan in planned)
            {
                plan.Legacy.UpgradeLegacyData();
            }

            for (int i = 0; i < planned.Count; i++)
            {
                Planned plan = planned[i];
                int index = IndexOf(plan.Block, plan.Legacy);
                string fromType = plan.Legacy.GetType().Name;

                Convert(plan.Block, plan.Legacy, index, plan.Conversion, recordUndo);
                migrations?.Add(new HyphrationMigration
                {
                    Key = $"{plan.Block.BlockName}, command #{index}",
                    Kind = MigrationKind,
                    FromType = $"{fromType} (legacy)",
                    // ^Both usually share a short name, so say which is which
                    ToType = $"{plan.Conversion.Hyphommand.Name} (Hyphommand)",
                    Source = flowchart.name
                });
            }

            return planned.Count;
        }

        private sealed class Planned
        {
            public Block Block;
            public Command Legacy;
            public Conversion Conversion;
        }

        private static List<Planned> CollectMigratable(Flowchart flowchart, bool warn,
            List<HyphrationMigration> migrations = null)
        {
            var results = new List<Planned>();
            Block[] blocks = flowchart.GetComponentsInChildren<Block>(true);
            foreach (Block block in blocks)
            {
                if (block == null || !ReferenceEquals(block.ParentFlowchart, flowchart))
                {
                    continue;
                }

                CollectFrom(block, flowchart, warn, migrations, results);
            }

            return results;
        }

        private static void CollectFrom(Block block, Flowchart flowchart, bool warn,
            List<HyphrationMigration> migrations, List<Planned> results)
        {
            var legacyCommands = new List<Command>();
            foreach (ICommand commandEl in block.CommandList)
            {
                if (commandEl is Command legacy && legacy != null)
                {
                    legacyCommands.Add(legacy);
                }
            }

            bool flowCantChange = legacyCommands.Exists(
                legacy => IsFlowStructure(legacy) && !CanConvert(legacy));
            foreach (Command legacy in legacyCommands)
            {
                Conversion conversion = ConversionFor(legacy);
                if (conversion == null)
                {
                    if (warn)
                    {
                        LogSkipped(block, flowchart, legacy,
                            "It has no Hyphommand successor to pass the torch to", migrations);
                    }
                    continue;
                }

                string skipReason = null;
                if (IsInherited(legacy))
                {
                    skipReason = "Inherited, so it has to be migrated in " + WhereItComesFrom(legacy);
                }
                else if (flowCantChange && IsFlowStructure(legacy))
                {
                    skipReason = "Another flow Command of this Block (If, Else, End, a loop " +
                        "or Break) can't be converted, and they have to change together";
                }

                if (skipReason == null)
                {
                    results.Add(new Planned { Block = block, Legacy = legacy, Conversion = conversion });
                    continue;
                }

                if (warn)
                {
                    LogSkipped(block, flowchart, legacy, skipReason, migrations);
                }
            }
        }

        private static bool IsFlowStructure(Command command)
        {
            return command is Condition ||
                command is Legacy.Else ||
                command is Legacy.End ||
                command is Legacy.Break;
        }

        // Whether it's a Command that gets converted, and one that's possible to
        private static bool CanConvert(Command command)
        {
            return ConversionFor(command) != null && !IsInherited(command);
        }

        // A Command the instance (or variant) added itself can be replaced right there. One
        // inherited from the prefab can't be removed by an instance.
        private static bool IsInherited(Command command)
        {
            return PrefabUtility.IsPartOfPrefabInstance(command) &&
                !PrefabUtility.IsAddedComponentOverride(command);
        }

        private static string WhereItComesFrom(Command command)
        {
            UnityObj source = PrefabUtility.GetCorrespondingObjectFromSource(command);
            return source != null ?
                $"'{AssetDatabase.GetAssetPath(source)}'" :
                "the prefab it comes from";
        }

        private static void LogSkipped(Block block, Flowchart flowchart, Command legacy,
            string reason, List<HyphrationMigration> migrations)
        {
            string logMessage = $"Skipped {legacy.GetType().Name} on Block " +
                $"'{block.BlockName}' of '{flowchart.name}': {reason}.";
            Debug.LogWarning(logMessage, block);
            migrations?.Add(new HyphrationMigration
            {
                Key = $"{block.BlockName}, command #{IndexOf(block, legacy)}",
                Kind = MigrationKind,
                FromType = $"{legacy.GetType().Name} (legacy)",
                Source = flowchart.name,
                SkipReason = reason
            });
        }

        private static int IndexOf(Block block, Command legacy)
        {
            IReadOnlyList<ICommand> commands = block.CommandList;
            for (int i = 0; i < commands.Count; i++)
            {
                if (ReferenceEquals(commands[i], legacy))
                {
                    return i;
                }
            }

            return -1;
        }

        private static void Convert(Block block, Command legacy, int index,
            Conversion conversion, bool recordUndo)
        {
            if (recordUndo)
            {
                Undo.SetCurrentGroupName("Migrate Command");
            }

            var blockObject = new SerializedObject(block);

            // Made before anything changes, as it reads the legacy Command
            Hyphommand successor = legacy.PassTheTorch();

            RemoveFromLegacyList(blockObject, legacy);
            InsertHyphommand(blockObject, successor, index);
            Apply(blockObject, recordUndo);

            if (recordUndo)
            {
                Undo.DestroyObjectImmediate(legacy);
            }
            else
            {
                UnityObj.DestroyImmediate(legacy);
            }

            EditorUtility.SetDirty(block);
        }

        private static void RemoveFromLegacyList(SerializedObject blockObject, Command legacy)
        {
            SerializedProperty list = blockObject.FindProperty(LegacyListField);
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue == legacy)
                {
                    // Deleting an element that holds a reference only clears it, so clear
                    // it first to have it removed
                    element.objectReferenceValue = null;
                    list.DeleteArrayElementAtIndex(i);
                    return;
                }
            }
        }

        // The slots are the indexes the Hyphommands take in the full order, ascending, so the
        // new one goes in front of every Hyphommand that comes later. Returns where it went.
        private static int InsertHyphommand(SerializedObject blockObject, Hyphommand successor,
            int index)
        {
            SerializedProperty hyphommands = blockObject.FindProperty(HyphommandsField);
            SerializedProperty slots = blockObject.FindProperty(SlotsField);

            int position = 0;
            while (position < slots.arraySize &&
                slots.GetArrayElementAtIndex(position).intValue < index)
            {
                position++;
            }

            hyphommands.InsertArrayElementAtIndex(position);
            hyphommands.GetArrayElementAtIndex(position).managedReferenceValue = successor;
            slots.InsertArrayElementAtIndex(position);
            slots.GetArrayElementAtIndex(position).intValue = index;
            return position;
        }

        private static void Apply(SerializedObject serializedObject, bool recordUndo)
        {
            if (recordUndo)
            {
                serializedObject.ApplyModifiedProperties();
            }
            else
            {
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }
        }

    }
}
