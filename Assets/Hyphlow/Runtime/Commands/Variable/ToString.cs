using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Stores the result of a ToString on given variable in a string.
    /// </summary>
    [Serializable]
    [CommandInfo("Variable",
                 "To String",
                 "Stores the result of a ToString on given variable in a string.",
                 priority: 1)]
    public class ToString : Hyphommand
    {
        [Tooltip("Target variable to get a string ver of.")]
        [SerializeField] protected internal VariableReference _targetVariable = new VariableReference();

        [Tooltip("Where the string ver gets stored.")]
        [ContentTypeConstraint(typeof(string))]
        [SerializeField] protected internal VariableReference _outValue = new VariableReference();

        [Tooltip("Optional formatting (especially useful for numerics).")]
        [SerializeField] protected internal StringData _format = new StringData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_format);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (HasBothVariables())
            {
                _outValue.SetValue(DecideTargValStr());
            }

            Continue();
        }

        private bool HasBothVariables()
        {
            bool result = _targetVariable.Variable != null && _outValue.Variable != null;
            if (!result)
            {
                _logMessage = $"{LocationIdentifier}: ToString needs both a target variable " +
                    $"and an output variable. Target: {_targetVariable.VarKey}, output: " +
                    $"{_outValue.VarKey}";
                Debug.LogWarning(_logMessage);
            }

            return result;
        }

        private string DecideTargValStr()
        {
            object targVal = _targetVariable.Variable.BoxedValue;
            if (targVal == null)
            {
                return "null";
            }

            bool shouldFormat = !string.IsNullOrEmpty(_format.Value);
            return shouldFormat ?
                string.Format("{0:" + _format.Value + "}", targVal) :
                targVal.ToString();
        }

        public override string GetSummary()
        {
            if (_targetVariable.Variable == null)
            {
                return "Error: Target Variable not selected";
            }

            if (_outValue.Variable == null)
            {
                return "Error: outValue not set";
            }

            return $"{_targetVariable.VarKey}.ToString into {_outValue.VarKey}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, _targetVariable.Variable) ||
                ReferenceEquals(_outValue.Variable, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Variables;
        }
    }
}
