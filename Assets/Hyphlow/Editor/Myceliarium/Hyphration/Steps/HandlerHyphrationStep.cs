using AtMycelia.Hyphlow.EditorExt;
using System.Collections.Generic;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// Legacy event handler components on Blocks become Hyphandlers.
    /// </summary>
    internal sealed class HandlerHyphrationStep : HyphrationStep
    {
        public override int Priority => HyphrationOrder.Handlers;
        public override string Name => "Event handlers";

        public override int Migrate(Flowchart flowchart, bool recordUndo,
            List<LegacyVariableConverter.Migration> migrations)
        {
            return LegacyHandlerConverter.MigrateFlowchart(flowchart, recordUndo, migrations);
        }

        public override int CountMigratable(Flowchart flowchart)
        {
            return LegacyHandlerConverter.CountMigratable(flowchart);
        }
    }
}
