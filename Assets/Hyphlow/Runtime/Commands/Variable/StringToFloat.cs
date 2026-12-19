using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Converts a string into a float.
    /// </summary>
    [Serializable]
    [CommandInfo("Variable",
                 "StringToFloat",
                 "Converts a string into a float",
                 priority: 1)]
    public class StringToFloat : Hyphommand
    {
        [SerializeField] protected internal StringData _input = new StringData();

        [Tooltip("Where the float gets stored.")]
        [ContentTypeConstraint(typeof(float), typeof(double))]
        [SerializeField] protected internal VariableReference _output = new VariableReference();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_input);
        }

        public override void OnEnter()
        {
            base.OnEnter();

            if (_output.Variable == null)
            {
                _logMessage = $"{LocationIdentifier}: no output variable selected.";
                Debug.LogWarning(_logMessage);
                Continue();
                return;
            }

            string stringToWorkWith = _input.Value;

            // Even InputFields that allow only numbers can have text that consists only of a period.
            if (stringToWorkWith == ".")
            {
                _output.SetValue(0f);
            }
            else if (float.TryParse(stringToWorkWith, out float result))
            {
                _output.SetValue(result);
            }
            else
            {
                _logMessage = $"{LocationIdentifier}: '{stringToWorkWith}' is not a valid " +
                    "string to convert to a float.";
                Debug.LogError(_logMessage);
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_output.Variable == null)
            {
                return "Error: Output variable not selected";
            }

            return $"{_output.VarKey} = float of {_input.Value}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_output.Variable, variable) ||
                ReferenceEquals(_input.VarRef, variable);
        }
    }
}
