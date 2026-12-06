using AtMycelia.Hyphlow.EditorExt;
using System.Collections.Generic;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// VectorTwo, VectorThree and VectorFour Muscariables become VectorMuscariables.
    /// </summary>
    internal sealed class VectorHyphrationStep : HyphrationStep
    {
        private const LegacyVariableConverter.Kinds Kind = LegacyVariableConverter.Kinds.Vectors;

        public override int Priority => HyphrationOrder.Vectors;
        public override string Name => "Vector variables";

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
