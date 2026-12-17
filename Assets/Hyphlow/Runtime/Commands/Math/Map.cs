using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Map a value that exists in 1 range of numbers to another.
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Map",
                 "Map a value that exists in 1 range of numbers to another.",
                 priority: 1)]
    public class Map : Hyphommand
    {
        [SerializeField] protected internal FloatData _initialRangeLower = new FloatData(0);
        [SerializeField] protected internal FloatData _initialRangeUpper = new FloatData(1);
        [SerializeField] protected internal FloatData _value = new FloatData();

        [SerializeField] protected internal FloatData _newRangeLower = new FloatData(0);
        [SerializeField] protected internal FloatData _newRangeUpper = new FloatData(1);

        [SerializeField] protected internal FloatData _outValue = new FloatData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_initialRangeLower);
            _variableDataCache.Add(_initialRangeUpper);
            _variableDataCache.Add(_value);
            _variableDataCache.Add(_newRangeLower);
            _variableDataCache.Add(_newRangeUpper);
            _variableDataCache.Add(_outValue);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            float initialSize = _initialRangeUpper.Value - _initialRangeLower.Value;
            float percentage = (_value.Value - _initialRangeLower.Value) / initialSize;

            float newSize = _newRangeUpper.Value - _newRangeLower.Value;
            _outValue.Value = percentage * newSize + _newRangeLower.Value;

            Continue();
        }

        public override string GetSummary()
        {
            return $"Map [{_initialRangeLower.GetDescription()}-{_initialRangeUpper.GetDescription()}]" +
                $" to [{_newRangeLower.GetDescription()}-{_newRangeUpper.GetDescription()}]";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_initialRangeLower.VarRef, variable) ||
                ReferenceEquals(_initialRangeUpper.VarRef, variable) ||
                ReferenceEquals(_value.VarRef, variable) ||
                ReferenceEquals(_newRangeLower.VarRef, variable) ||
                ReferenceEquals(_newRangeUpper.VarRef, variable) ||
                ReferenceEquals(_outValue.VarRef, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
