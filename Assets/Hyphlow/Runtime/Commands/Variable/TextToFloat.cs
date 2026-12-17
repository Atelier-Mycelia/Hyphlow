using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Takes the value of a Text field and applies the float version of it to a Float Variable.
    /// </summary>
    [Serializable]
    [CommandInfo("Variable",
                 "Text To Float",
                 "Takes the value of a Text field and applies the float version of it to a Float Variable",
                 priority: 1)]
    public class TextToFloat : Hyphommand
    {
        [SerializeField] protected internal GameObjectData _hasTextField = new GameObjectData();

        [Tooltip("Where the float gets stored.")]
        [ContentTypeConstraint(typeof(float), typeof(double))]
        [SerializeField] protected internal VariableReference _output = new VariableReference();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_hasTextField);
        }

        public override void OnEnter()
        {
            base.OnEnter();

            if (!TryReadText(out string text))
            {
                _logMessage = $"{LocationIdentifier}: there's no text field, or no output " +
                    "variable, to work with.";
                Debug.LogError(_logMessage);
                Continue();
                return;
            }

            // Even InputFields that allow only numbers can have text that consists only of a period.
            if (text == ".")
            {
                _output.SetValue(0f);
            }
            else if (float.TryParse(text, out float result))
            {
                _output.SetValue(result);
            }
            else
            {
                _logMessage = $"{LocationIdentifier}: can't convert the text '{text}' to a float.";
                Debug.LogError(_logMessage);
            }

            Continue();
        }

        private bool TryReadText(out string text)
        {
            text = null;
            GameObject holder = _hasTextField.Value;
            if (holder == null || _output.Variable == null)
            {
                return false;
            }

            var legacyText = holder.GetComponent<Text>();
            if (legacyText != null)
            {
                text = legacyText.text;
                return true;
            }

            var tmproText = holder.GetComponent<TMP_Text>();
            if (tmproText != null)
            {
                text = tmproText.text;
                return true;
            }

            return false;
        }

        public override string GetSummary()
        {
            if (_output.Variable == null)
            {
                return "Error: Output variable not selected";
            }

            return $"{_output.VarKey} = float of the text in {_hasTextField.Value?.name}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_output.Variable, variable) ||
                ReferenceEquals(_hasTextField.VarRef, variable);
        }
    }
}
