using System;
using UnityEngine;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// VectorTwo, VectorThree and VectorFour Muscariables become VectorMuscariables, which
	/// keep the dimension the old type had.
	/// </summary>
	internal sealed class VectorMigrator : SupersededVariableMigrator
	{
		public override int Priority => HyphrationOrder.Vectors;

		public override bool CanMigrate(IVariable variable)
		{
			return variable is VectorTwoMuscariable ||
				variable is VectorThreeMuscariable ||
				variable is VectorFourMuscariable;
		}

		public override Muscariable ReplacementFor(Muscariable old)
		{
			// Unity pads Vector2s and Vector3s with zeroes, the way VectorMuscariable does
			Vector4 start, current;
			VectorDimension dimension;
			switch (old)
			{
				case VectorTwoMuscariable twoVar:
					start = twoVar.StartValue;
					current = twoVar.Value;
					dimension = VectorDimension.TwoD;
					break;

				case VectorThreeMuscariable threeVar:
					start = threeVar.StartValue;
					current = threeVar.Value;
					dimension = VectorDimension.ThreeD;
					break;

				case VectorFourMuscariable fourVar:
					start = fourVar.StartValue;
					current = fourVar.Value;
					dimension = VectorDimension.FourD;
					break;

				default:
					string logMessage = $"{old.GetType().Name} isn't one of the types " +
						"VectorMuscariable replaces.";
					throw new ArgumentException(logMessage, nameof(old));
			}

			var vector = new VectorMuscariable
			{
				Key = old.Key,
				ItemId = old.ItemId,
				Scope = old.Scope,
				Dimension = dimension
			};
			vector.Init(start); // Sets the start value, and the current one along with it
			vector.Value = current;
			return vector;
		}
	}
}
