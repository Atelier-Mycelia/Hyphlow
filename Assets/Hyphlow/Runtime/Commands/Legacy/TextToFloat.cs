using UnityEngine.Serialization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.TextToFloat))]
    [CommandInfo("Variable",
        "Text To Float",
        "Takes the value of a Text field and applies the float version of it to a Float Variable", VisibleToUser = false)]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class TextToFloat : Command
    {
        [SerializeField] [FormerlySerializedAs("hasTextField")]
protected GameObjectData hasTextField;
        [Tooltip("Where the float gets stored.")]
        [ContentTypeConstraint(typeof(float), typeof(double))]
        [SerializeField] protected VariableReference _output = new VariableReference();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(hasTextField);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (hasTextField.Value != null)
            {
                legacyText = hasTextField.Value.GetComponent<Text>();
                tmproText = hasTextField.Value.GetComponent<TMP_Text>();
            }
            
            if (!HasValidTextField() || _output.Variable == null)
            {
                string format = "TextToFloat Command in {0}'s Flowchart: I ain't got no text field to work with! ;_;";
                string errorMessage = string.Format(format, this.gameObject.name);

                Debug.LogError(errorMessage);
                Continue();
                return;
            }

            string textToWorkWith = "";

            if (legacyText != null)
            {
                textToWorkWith = legacyText.text;
            }
            else if (tmproText != null)
            {
                textToWorkWith = tmproText.text;
            }

            float result;

            // Even InputFields that allow only numbers can have text that consists only of a period.
            if (textToWorkWith == ".")
            {
                result = 0;
            }
            else
            {
                bool parseSuccess = float.TryParse(textToWorkWith, out result);

                if (parseSuccess)
                {
                    _output.SetValue(result);
                }
                else
                {
                    string format = "StringToFloat Command in Block {0} of {1}'s Flowchart: I can't convert the text '{2}' to a float! ;_;";
                    string errorMessage = string.Format(format, this.ParentBlock.BlockName,
                        this.gameObject.name, textToWorkWith);
                    Debug.LogError(errorMessage);
                }
            }

            Continue();
        }

        protected Text legacyText;
        protected TMP_Text tmproText;

        protected virtual bool HasValidTextField()
        {
            return legacyText != null || tmproText != null;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_output.Variable, variable) ||
                ReferenceEquals(hasTextField.VarRef, variable);
        }

        #region Backwards Compatibility
        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (Variable.CanBeLinkedTo(_oldOutput))
            {
                _output.Variable = _oldOutput;
                _oldOutput = null;
            }
        }

        [SerializeField, HideInInspector]
        [FormerlySerializedAs("output")]
        protected FloatVariable _oldOutput;
        #endregion


#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.TextToFloat)successor;
            next._hasTextField = hasTextField;
            next._output = _output;
        }
#endif
    }
}
