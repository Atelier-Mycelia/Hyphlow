using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Command to execute and store the result of a Sign
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Sign",
                 "Command to execute and store the result of a Sign",
                 priority: 1)]
    public class Sign : UnaryMathHyphommand
    {
        protected override float Calculate(float value)
        {
            return Mathf.Sign(value);
        }
    }
}
