using AtMycelia.Hyphlow.EditorExt;
using System.Collections.Generic;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// Int, Float and Double Muscariables become NumberMuscariables.
    /// </summary>
    internal sealed class NumberHyphrationStep : HyphrationStep
    {
        private const LegacyVariableConverter.Kinds Kind = LegacyVariableConverter.Kinds.Numbers;

        public override int Priority => HyphrationOrder.Numbers;
        public override string Name => "Numeric variables";

        public override int Migrate(Flowchart flowchart, bool recordUndo,
            List<LegacyVariableConverter.Migration> migrations)
        {
            return LegacyVariableConverter.MigrateFlowchart(flowchart, recordUndo, migrations, Kind);
        }

        public override int CountMigratable(Flowchart flowchart)
        {
            return LegacyVariableConverter.CountMigratable(flowchart, Kind);
        }

        public override int MigrateSet(VariableSet set,
            List<LegacyVariableConverter.Migration> migrations)
        {
            return LegacyVariableConverter.MigrateSet(set, migrations, Kind);
        }

        public override int CountMigratable(VariableSet set)
        {
            return LegacyVariableConverter.CountMigratable(set, Kind);
        }
    }
}
