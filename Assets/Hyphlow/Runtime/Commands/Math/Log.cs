using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Command to execute and store the result of a Log
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Log",
                 "Command to execute and store the result of a Log",
                 priority: 1)]
    public class Log : UnaryMathHyphommand
    {
        public enum Mode
        {
            Base10,
            Natural
        }

        [Tooltip("Which log to use, natural or base 10")]
        [SerializeField] protected internal Mode _mode = Mode.Natural;

        protected override float Calculate(float value)
        {
            return _mode == Mode.Base10 ?
                Mathf.Log10(value) :
                Mathf.Log(value);
        }

        public override string GetSummary()
        {
            return $"{_mode} {base.GetSummary()}";
        }
    }
}
