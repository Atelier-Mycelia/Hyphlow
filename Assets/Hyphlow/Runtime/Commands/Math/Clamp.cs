using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Command to contain a value between a lower and upper bound, with optional wrapping modes
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Clamp",
                 "Command to contain a value between a lower and upper bound, with optional wrapping modes",
                 priority: 1)]
    public class Clamp : Hyphommand
    {
        public enum Mode
        {
            Clamp,
            Repeat,
            PingPong
        }

        [SerializeField] protected internal Mode _mode = Mode.Clamp;

        [SerializeField] protected internal FloatData _lower = new FloatData();
        [SerializeField] protected internal FloatData _upper = new FloatData();
        [SerializeField] protected internal FloatData _value = new FloatData();

        [Tooltip("Result put here, if using pingpong don't use the same var for value as outValue.")]
        [SerializeField] protected internal FloatData _outValue = new FloatData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_lower);
            _variableDataCache.Add(_upper);
            _variableDataCache.Add(_value);
            _variableDataCache.Add(_outValue);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            float lower = _lower.Value;
            float upper = _upper.Value;
            float value = _value.Value;

            switch (_mode)
            {
                case Mode.Clamp:
                    _outValue.Value = Mathf.Clamp(value, lower, upper);
                    break;
                case Mode.Repeat:
                    _outValue.Value = Mathf.Repeat(value - lower, upper - lower) + lower;
                    break;
                case Mode.PingPong:
                    _outValue.Value = Mathf.PingPong(value - lower, upper - lower) + lower;
                    break;
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_outValue.VarRef == null)
            {
                return "Error: no output value selected";
            }

            string wrapping = _mode != Mode.Clamp ?
                $" & {_mode}" :
                "";
            return $"{_outValue.VarRef.Key} = {Mode.Clamp}{wrapping}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_lower.VarRef, variable) ||
                ReferenceEquals(_upper.VarRef, variable) ||
                ReferenceEquals(_value.VarRef, variable) ||
                ReferenceEquals(_outValue.VarRef, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
