using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Attempts to parse a string into a given fungus variable type, such as integer or float
    /// </summary>
    [CommandInfo("Variable",
                 "From String",
                 "Attempts to parse a string into a given fungus variable type, such as integer or float",
                 priority: 1)]
    [Serializable]
    public class FromString : Hyphommand
    {
        [Tooltip("Source of string data to parse into another variables value")]
        [ContentTypeConstraint(typeof(string))]
        [SerializeField] protected internal VariableReference _sourceString = new VariableReference();

        [Tooltip("The variable type to be parsed and value stored within")]
        [ContentTypeConstraint(typeof(int), typeof(float), typeof(double))]
        [SerializeField] protected internal VariableReference _outValue = new VariableReference();

        public override void OnEnter()
        {
            bool canParse = _sourceString.Variable != null && _outValue.Variable != null;
            if (canParse)
            {
                string text = _sourceString.Variable.BoxedValue as string;
                double asDouble = System.Convert.ToDouble(text,
                    System.Globalization.CultureInfo.CurrentCulture);

                if (_outValue.VarContentType == typeof(int))
                {
                    _outValue.SetValue((int)asDouble);
                }
                else
                {
                    _outValue.SetValue(asDouble);
                }
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_sourceString.Variable == null)
            {
                return "Error: No source string selected";
            }

            if (_outValue.Variable == null)
            {
                return "Error: No type and storage variable selected";
            }

            return _outValue.VarKey + ".Parse " + _sourceString.VarKey;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, _sourceString.Variable) ||
                ReferenceEquals(variable, _outValue.Variable);
        }

        public override Color GetButtonColor()
        {
            return new Color32(253, 253, 150, 255);
        }
    }
}
