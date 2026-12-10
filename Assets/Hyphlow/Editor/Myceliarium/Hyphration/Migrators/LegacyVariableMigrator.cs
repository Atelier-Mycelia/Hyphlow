using AtMycelia.Hyphlow.EditorExt;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Legacy (Fungus-style) Variable components become Muscariables.
	/// </summary>
	internal sealed class LegacyVariableMigrator : VariableMigrator
	{
		public override int Priority => HyphrationOrder.LegacyVariables;

		protected override LegacyVariableConverter.Kinds Kind =>
			LegacyVariableConverter.Kinds.LegacyComponents;
	}
}
