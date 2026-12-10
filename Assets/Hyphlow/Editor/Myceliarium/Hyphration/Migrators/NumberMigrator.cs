using AtMycelia.Hyphlow.EditorExt;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Int, Float and Double Muscariables become NumberMuscariables.
	/// </summary>
	internal sealed class NumberMigrator : VariableMigrator
	{
		public override int Priority => HyphrationOrder.Numbers;

		protected override LegacyVariableConverter.Kinds Kind =>
			LegacyVariableConverter.Kinds.Numbers;
	}
}
