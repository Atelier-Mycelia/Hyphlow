using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Pass a value through an AnimationCurve
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Curve",
                 "Pass a value through an AnimationCurve",
                 priority: 1)]
    public class Curve : UnaryMathHyphommand
    {
        [SerializeField] protected internal AnimationCurve _curve = AnimationCurve.Linear(0, 0, 1, 1);

        protected override float Calculate(float value)
        {
            return _curve.Evaluate(value);
        }
    }
}
