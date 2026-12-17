using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Attempts to parse a string into a given fungus variable type, such as integer or float
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.FromString))]
    [CommandInfo("Variable",
                 "From String",
                 "Attempts to parse a string into a given fungus variable type, such as integer or float", VisibleToUser = false)]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class FromString : Command
    {
        [Tooltip("Source of string data to parse into another variables value")]
        [ContentTypeConstraint(typeof(string))]
        [SerializeField] protected VariableReference _sourceString = new VariableReference();

        [Tooltip("The variable type to be parsed and value stored within")]
        [ContentTypeConstraint(typeof(int), typeof(float), typeof(double))]
        [SerializeField] protected VariableReference _outValue = new VariableReference();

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

        #region Backwards Compatibility
        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (Variable.CanBeLinkedTo(_oldSourceString))
            {
                _sourceString.Variable = _oldSourceString;
                _oldSourceString = null;
            }
            if (Variable.CanBeLinkedTo(_oldOutValue))
            {
                _outValue.Variable = _oldOutValue;
                _oldOutValue = null;
            }
        }

        [SerializeField, HideInInspector]
        [FormerlySerializedAs("sourceString")]
        protected StringVariable _oldSourceString;

        [SerializeField, HideInInspector]
        [FormerlySerializedAs("outValue")]
        protected Variable _oldOutValue;
        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.FromString)successor;
            next._sourceString = _sourceString;
            next._outValue = _outValue;
        }
#endif
    }
}
