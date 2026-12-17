using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Command to execute and store the result of basic trigonometry
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Trig",
                 "Command to execute and store the result of basic trigonometry",
                 priority: 1)]
    public class Trig : UnaryMathHyphommand
    {
        public enum Function
        {
            Rad2Deg,
            Deg2Rad,
            ACos,
            ASin,
            ATan,
            Cos,
            Sin,
            Tan
        }

        [Tooltip("Trigonometric function to run.")]
        [SerializeField] protected internal Function _function = Function.Sin;

        protected override float Calculate(float value)
        {
            switch (_function)
            {
                case Function.Rad2Deg:
                    return value * Mathf.Rad2Deg;
                case Function.Deg2Rad:
                    return value * Mathf.Deg2Rad;
                case Function.ACos:
                    return Mathf.Acos(value);
                case Function.ASin:
                    return Mathf.Asin(value);
                case Function.ATan:
                    return Mathf.Atan(value);
                case Function.Cos:
                    return Mathf.Cos(value);
                case Function.Sin:
                    return Mathf.Sin(value);
                case Function.Tan:
                    return Mathf.Tan(value);
                default:
                    return value;
            }
        }

        public override string GetSummary()
        {
            return $"{_function} {base.GetSummary()}";
        }
    }
}
