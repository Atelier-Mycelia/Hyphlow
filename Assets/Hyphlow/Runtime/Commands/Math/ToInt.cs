using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Command to execute and store the result of a float to int conversion
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "ToInt",
                 "Command to execute and store the result of a float to int conversion",
                 priority: 1)]
    public class ToInt : Hyphommand
    {
        public enum Mode
        {
            RoundToInt,
            FloorToInt,
            CeilToInt,
        }

        [Tooltip("To integer mode; round, floor or ceil.")]
        [SerializeField] protected internal Mode _function = Mode.RoundToInt;

        [Tooltip("Value to be passed in to the function.")]
        [SerializeField] protected internal FloatData _inValue = new FloatData();

        [Tooltip("Where the result of the function is stored.")]
        [SerializeField] protected internal IntegerData _outValue = new IntegerData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_inValue);
            _variableDataCache.Add(_outValue);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            switch (_function)
            {
                case Mode.RoundToInt:
                    _outValue.Value = Mathf.RoundToInt(_inValue.Value);
                    break;
                case Mode.FloorToInt:
                    _outValue.Value = Mathf.FloorToInt(_inValue.Value);
                    break;
                case Mode.CeilToInt:
                    _outValue.Value = Mathf.CeilToInt(_inValue.Value);
                    break;
            }

            Continue();
        }

        public override string GetSummary()
        {
            return $"{_function} in: {_inValue.GetDescription()}, out: {_outValue.GetDescription()}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, _inValue.VarRef) ||
                ReferenceEquals(variable, _outValue.VarRef);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
