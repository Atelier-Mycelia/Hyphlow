using AtMycelia.Hyphlow.EditorExt;
using System.Collections.Generic;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// Legacy (Fungus-style) Variable components become Muscariables. Runs after the handlers, since those may refer to the components this destroys.
    /// </summary>
    internal sealed class LegacyVariableHyphrationStep : HyphrationStep
    {
        private const LegacyVariableConverter.Kinds Kind = LegacyVariableConverter.Kinds.LegacyComponents;

        public override int Priority => HyphrationOrder.LegacyVariables;
        public override string Name => "Legacy variables";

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
