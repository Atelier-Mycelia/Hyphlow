using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Command to store the min or max of 2 values
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "MinMax",
                 "Command to store the min or max of 2 values",
                 priority: 1)]
    public class MinMax : Hyphommand
    {
        public enum Function
        {
            Min,
            Max
        }

        [Tooltip("Min Or Max")]
        [SerializeField] protected internal Function _function = Function.Min;

        [SerializeField] protected internal FloatData _inLhsValue = new FloatData();
        [SerializeField] protected internal FloatData _inRhsValue = new FloatData();

        [Tooltip("Where the result of the function is stored.")]
        [SerializeField] protected internal FloatData _outValue = new FloatData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_inLhsValue);
            _variableDataCache.Add(_inRhsValue);
            _variableDataCache.Add(_outValue);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            _outValue.Value = _function == Function.Min ?
                Mathf.Min(_inLhsValue.Value, _inRhsValue.Value) :
                Mathf.Max(_inLhsValue.Value, _inRhsValue.Value);

            Continue();
        }

        public override string GetSummary()
        {
            return $"{_function} out: {_outValue.GetDescription()} " +
                $"[{_inLhsValue.GetDescription()} - {_inRhsValue.GetDescription()}]";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_inLhsValue.VarRef, variable) ||
                ReferenceEquals(_inRhsValue.VarRef, variable) ||
                ReferenceEquals(_outValue.VarRef, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
