namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// One kind of conversion Hyphration does. Implement one or more of the interfaces
	/// that derive from this to say what it converts. Implementors with a parameterless
	/// constructor are found automatically (see <see cref="HyphrationMigrators"/>).
	/// </summary>
	public interface IHyphrationMigrator
	{
		/// <summary>
		/// Lower values run first.
		/// </summary>
		int Priority { get; }
	}

	public interface IVariableSetMigrator : IHyphrationMigrator
	{
		int CountMigratable(VariableSet set);

		/// <summary>
		/// Converts what this is about on the set, describing each item in the entry.
		/// Saving is up to the caller.
		/// </summary>
		void Migrate(VariableSet set, HyphrationLogEntry entry);
	}

	public interface IFlowchartMigrator : IHyphrationMigrator
	{
		int CountMigratable(Flowchart flowchart);

		/// <summary>
		/// Converts what this is about on the Flowchart, describing each item in the entry.
		/// Saving is up to the caller, and no Undo is recorded.
		/// </summary>
		void Migrate(Flowchart flowchart, HyphrationLogEntry entry);
	}
}
