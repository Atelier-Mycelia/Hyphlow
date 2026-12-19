using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Command to execute and store the result of a Sqrt
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Sqrt",
                 "Command to execute and store the result of a Sqrt",
                 priority: 1)]
    public class Sqrt : UnaryMathHyphommand
    {
        protected override float Calculate(float value)
        {
            return Mathf.Sqrt(value);
        }
    }
}
