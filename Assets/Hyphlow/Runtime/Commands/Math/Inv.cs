using System;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Multiplicative Inverse of a float (1/f)
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Inverse",
                 "Multiplicative Inverse of a float (1/f)",
                 priority: 1)]
    public class Inv : UnaryMathHyphommand
    {
        protected override float Calculate(float value)
        {
            return value != 0 ?
                1.0f / value :
                0.0f;
        }
    }
}
