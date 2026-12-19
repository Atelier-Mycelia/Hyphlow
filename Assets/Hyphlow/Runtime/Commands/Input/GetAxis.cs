using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Store Input.GetAxis in a variable
    /// </summary>
    [Serializable]
    [CommandInfo("Input",
                 "GetAxis",
                 "Store Input.GetAxis in a variable",
                 priority: 1)]
    public class GetAxis : Hyphommand
    {
        [SerializeField] protected internal StringData _axisName = new StringData("");

        [Tooltip("If true, calls GetAxisRaw instead of GetAxis")]
        [SerializeField] protected internal BooleanData _useRaw = new BooleanData(false);

        [Tooltip("Float to store the value of the GetAxis")]
        [ContentTypeConstraint(typeof(float), typeof(double))]
        [SerializeField] protected internal VariableReference _outValue = new VariableReference();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_axisName);
            _variableDataCache.Add(_useRaw);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_outValue.Variable == null)
            {
                Debug.LogWarning($"No variable selected to store the result of GetAxis for axis {_axisName.Value}");
                Continue();
                return;
            }

            float value = _useRaw.Value ?
                Input.GetAxisRaw(_axisName.Value) :
                Input.GetAxis(_axisName.Value);
            _outValue.SetValue(value);

            Continue();
        }

        public override string GetSummary()
        {
            return _axisName.Value + (_useRaw.Value ? " Raw" : "");
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_axisName.VarRef, variable) ||
                ReferenceEquals(_useRaw.VarRef, variable) ||
                ReferenceEquals(_outValue.Variable, variable) ||
                base.HasReference(variable);
        }
    }
}
