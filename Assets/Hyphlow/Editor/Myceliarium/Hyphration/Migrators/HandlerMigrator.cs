using AtMycelia.Hyphlow.EditorExt;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Legacy event handler components on Blocks become Hyphandlers.
	/// </summary>
	internal sealed class HandlerMigrator : IFlowchartMigrator
	{
		public int Priority => HyphrationOrder.Handlers;

		public int CountMigratable(Flowchart flowchart)
		{
			return LegacyHandlerConverter.CountMigratable(flowchart);
		}

		public void Migrate(Flowchart flowchart, HyphrationLogEntry entry)
		{
			LegacyHandlerConverter.MigrateFlowchart(flowchart, recordUndo: false, entry.Migrations);
		}
	}
}
