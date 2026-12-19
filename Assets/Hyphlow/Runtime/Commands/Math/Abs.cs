using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Command to execute and store the result of a Abs
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Abs",
                 "Command to execute and store the result of a Abs",
                 priority: 1)]
    public class Abs : UnaryMathHyphommand
    {
        protected override float Calculate(float value)
        {
            return Mathf.Abs(value);
        }
    }
}
