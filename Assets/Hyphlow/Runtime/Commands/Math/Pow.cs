using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Raise a value to the power of another
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Pow",
                 "Raise a value to the power of another.",
                 priority: 1)]
    public class Pow : Hyphommand
    {
        [SerializeField] protected internal FloatData _baseValue = new FloatData();
        [SerializeField] protected internal FloatData _exponentValue = new FloatData();

        [Tooltip("Where the result of the function is stored.")]
        [SerializeField] protected internal FloatData _outValue = new FloatData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_baseValue);
            _variableDataCache.Add(_exponentValue);
            _variableDataCache.Add(_outValue);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            _outValue.Value = Mathf.Pow(_baseValue.Value, _exponentValue.Value);
            Continue();
        }

        public override string GetSummary()
        {
            if (_outValue.VarRef == null)
            {
                return "Error: No out value selected";
            }

            return $"{_outValue.VarRef.Key} = {_baseValue.GetDescription()}^{_exponentValue.GetDescription()}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_baseValue.VarRef, variable) ||
                ReferenceEquals(_exponentValue.VarRef, variable) ||
                ReferenceEquals(_outValue.VarRef, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
