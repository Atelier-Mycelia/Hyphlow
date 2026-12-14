using System;
using System.Globalization;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Int, Float and Double Muscariables become NumberMuscariables. Integers become
	/// whole-numbers-only ones, so that they keep behaving like integers.
	/// </summary>
	internal sealed class NumberMigrator : SupersededVariableMigrator
	{
		public override int Priority => HyphrationOrder.Numbers;

		public override bool CanMigrate(IVariable variable)
		{
			return variable is IntMuscariable ||
				variable is FloatMuscariable ||
				variable is DoubleMuscariable;
		}

		public override Muscariable ReplacementFor(Muscariable old)
		{
			double start, current;
			bool wholeNumsOnly = false;
			switch (old)
			{
				case IntMuscariable intVar:
					start = intVar.StartValue;
					current = intVar.Value;
					wholeNumsOnly = true;
					break;

				case FloatMuscariable floatVar:
					start = FloatToDouble(floatVar.StartValue);
					current = FloatToDouble(floatVar.Value);
					break;

				case DoubleMuscariable doubleVar:
					start = doubleVar.StartValue;
					current = doubleVar.Value;
					break;

				default:
					string logMessage = $"{old.GetType().Name} isn't one of the types " +
						"NumberMuscariable replaces.";
					throw new ArgumentException(logMessage, nameof(old));
			}

			var number = new NumberMuscariable
			{
				Key = old.Key,
				ItemId = old.ItemId,
				Scope = old.Scope,
				WholeNumsOnly = wholeNumsOnly
			};
			number.Init(start); // Sets the start value, and the current one along with it
			number.Value = current;
			return number;
		}

		// A plain cast would turn a float like 0.4 into 0.4000000059604645, since that's the
		// double closest to the float's exact binary value. Going through the float's
		// shortest round-trip text gives the number the user actually typed.
		private static double FloatToDouble(float value)
		{
			if (float.IsNaN(value) || float.IsInfinity(value))
			{
				return value;
			}

			string valueStr = value.ToString("R", CultureInfo.InvariantCulture);
			return double.Parse(valueStr, CultureInfo.InvariantCulture);
		}
	}
}
