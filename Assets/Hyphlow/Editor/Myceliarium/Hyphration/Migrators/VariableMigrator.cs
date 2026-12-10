using AtMycelia.Hyphlow.EditorExt;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// What the variable migrators share: <see cref="LegacyVariableConverter"/> does the
	/// work, and each of them only picks which kind of variable it's after.
	/// </summary>
	internal abstract class VariableMigrator : IVariableSetMigrator, IFlowchartMigrator
	{
		public abstract int Priority { get; }

		protected abstract LegacyVariableConverter.Kinds Kind { get; }

		public int CountMigratable(VariableSet set)
		{
			return LegacyVariableConverter.CountMigratable(set, Kind);
		}

		public void Migrate(VariableSet set, HyphrationLogEntry entry)
		{
			LegacyVariableConverter.MigrateSet(set, entry.Migrations, Kind);
		}

		public int CountMigratable(Flowchart flowchart)
		{
			return LegacyVariableConverter.CountMigratable(flowchart, Kind);
		}

		public void Migrate(Flowchart flowchart, HyphrationLogEntry entry)
		{
			LegacyVariableConverter.MigrateFlowchart(flowchart, recordUndo: false,
				entry.Migrations, Kind);
		}
	}
}
