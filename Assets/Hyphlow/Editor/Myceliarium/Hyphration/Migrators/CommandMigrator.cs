using AtMycelia.Hyphlow.EditorExt;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Legacy Command components in Blocks become Hyphommands.
	/// </summary>
	internal sealed class CommandMigrator : IFlowchartMigrator
	{
		public int Priority => HyphrationOrder.Commands;

		public int CountMigratable(Flowchart flowchart)
		{
			return LegacyCommandConverter.CountMigratable(flowchart);
		}

		public void Migrate(Flowchart flowchart, HyphrationLogEntry entry)
		{
			LegacyCommandConverter.MigrateFlowchart(flowchart, recordUndo: false, entry.Migrations);
		}
	}
}
