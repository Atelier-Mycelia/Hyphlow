namespace AtMycelia.Hyphlow.EditorExt
{
	/// <summary>
	/// What happened to one item (a variable, usually) during a migration.
	/// </summary>
	public sealed class HyphrationMigration
	{
		/// <summary>
		/// The <see cref="Kind"/> of a legacy component that was removed because a
		/// Muscariable already stood in for it.
		/// </summary>
		public const string DuplicateKind = "Duplicate variable";

		/// <summary>
		/// The variable's key. For other kinds of item, whatever names it.
		/// </summary>
		public string Key { get; set; }

		/// <summary>
		/// What was migrated, when it isn't a variable. Null means a variable.
		/// </summary>
		public string Kind { get; set; }

		public string FromType { get; set; }
		public string ToType { get; set; }

		/// <summary>
		/// Why the item was left as it was. Null means it was migrated.
		/// </summary>
		public string SkipReason { get; set; }
		public bool WasSkipped => SkipReason != null;

		/// <summary>
		/// The Flowchart the item was on, or empty for Variable Sets.
		/// </summary>
		public string Source { get; set; }

		internal static HyphrationMigration ConversionSuccess(IVariable from, IVariable to, string source)
		{
			return new HyphrationMigration
			{
				Key = from.Key,
				FromType = from.GetType().Name,
				ToType = to.GetType().Name,
				Source = source
			};
		}
	}
}
