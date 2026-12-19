using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Command to execute and store the result of a Exp
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Exp",
                 "Command to execute and store the result of a Exp",
                 priority: 1)]
    public class Exp : UnaryMathHyphommand
    {
        protected override float Calculate(float value)
        {
            return Mathf.Exp(value);
        }
    }
}
