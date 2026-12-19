using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Command to execute and store the result of a Round
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Round",
                 "Command to execute and store the result of a Round.",
                 priority: 1)]
    public class Round : UnaryMathHyphommand
    {
        public enum Mode
        {
            Round,
            Floor,
            Ceil
        }

        [Tooltip("Mode; Round (closest), floor(smaller) or ceil(bigger).")]
        [SerializeField] protected internal Mode _function = Mode.Round;

        [SerializeField] protected internal IntegerData _decimalPlaces = new IntegerData(0);
        [SerializeField] protected internal BooleanData _fixedDecimalPlaces = new BooleanData(false);

        [Tooltip("Optional: also stores the result as text.")]
        [SerializeField] protected internal StringData _stringOutValue = new StringData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_decimalPlaces);
            _variableDataCache.Add(_fixedDecimalPlaces);
            _variableDataCache.Add(_stringOutValue);
        }

        protected override float Calculate(float value)
        {
            float scale = Mathf.Pow(10f, _decimalPlaces.Value);
            float scaled = value * scale;
            float rounded;
            switch (_function)
            {
                case Mode.Floor:
                    rounded = Mathf.Floor(scaled);
                    break;
                case Mode.Ceil:
                    rounded = Mathf.Ceil(scaled);
                    break;
                default:
                    rounded = Mathf.Round(scaled);
                    break;
            }

            float result = rounded / scale;
            // Here since the base class continues right after calculating
            WriteText(result);
            return result;
        }

        private void WriteText(float result)
        {
            if (!_stringOutValue.RepresentingVar)
            {
                return;
            }

            // "F2" for two decimal places keeps trailing zeros
            _stringOutValue.Value = _fixedDecimalPlaces.Value ?
                result.ToString("F" + _decimalPlaces.Value) :
                result.ToString();
        }

        public override string GetSummary()
        {
            string direction = _function switch
            {
                // The spaces keep the summary text aligned in the inspector
                Mode.Ceil => " UP",
                Mode.Floor => " DOWN",
                _ => ""
            };
            return $"Round {_inValue.GetDescription()}{direction} to {_decimalPlaces.GetDescription()} " +
                "decimal places";
        }

        public override bool HasReference(IVariable variable)
        {
            return base.HasReference(variable) ||
                ReferenceEquals(variable, _decimalPlaces.VarRef) ||
                ReferenceEquals(variable, _fixedDecimalPlaces.VarRef) ||
                ReferenceEquals(variable, _stringOutValue.VarRef);
        }
    }
}
