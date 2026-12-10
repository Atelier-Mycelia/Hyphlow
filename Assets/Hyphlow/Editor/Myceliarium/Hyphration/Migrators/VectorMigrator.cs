using AtMycelia.Hyphlow.EditorExt;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// VectorTwo, VectorThree and VectorFour Muscariables become VectorMuscariables.
	/// </summary>
	internal sealed class VectorMigrator : VariableMigrator
	{
		public override int Priority => HyphrationOrder.Vectors;

		protected override LegacyVariableConverter.Kinds Kind =>
			LegacyVariableConverter.Kinds.Vectors;
	}
}
