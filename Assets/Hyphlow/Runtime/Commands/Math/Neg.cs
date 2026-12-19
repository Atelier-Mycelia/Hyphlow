using System;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Negate a float
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Negate",
                 "Negate a float",
                 priority: 1)]
    public class Neg : UnaryMathHyphommand
    {
        protected override float Calculate(float value)
        {
            return -value;
        }
    }
}
