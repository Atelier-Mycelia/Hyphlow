using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Calculates the inverse lerp, the percentage a value is between two others.
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "InvLerp",
                 "Calculates the inverse lerp, the percentage a value is between two others.",
                 priority: 1)]
    public class InvLerp : Hyphommand
    {
        [Tooltip("Clamp percentage to 0-1?")]
        [SerializeField] protected internal bool _clampResult = true;

        [SerializeField] protected internal FloatData _a = new FloatData();
        [SerializeField] protected internal FloatData _b = new FloatData();
        [SerializeField] protected internal FloatData _value = new FloatData();

        [Tooltip("Where the result of the function is stored.")]
        [SerializeField] protected internal FloatData _outValue = new FloatData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_a);
            _variableDataCache.Add(_b);
            _variableDataCache.Add(_value);
            _variableDataCache.Add(_outValue);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            _outValue.Value = _clampResult ?
                Mathf.InverseLerp(_a.Value, _b.Value, _value.Value) :
                (_value.Value - _a.Value) / (_b.Value - _a.Value);

            Continue();
        }

        public override string GetSummary()
        {
            if (_outValue.VarRef == null)
            {
                return "Error: no out value selected";
            }

            return $"{_outValue.VarRef.Key} = [{_a.GetDescription()}-{_b.GetDescription()}]";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_a.VarRef, variable) ||
                ReferenceEquals(_b.VarRef, variable) ||
                ReferenceEquals(_value.VarRef, variable) ||
                ReferenceEquals(_outValue.VarRef, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
