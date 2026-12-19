using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Executes the block when an input field's text changes, whether that's a uGUI InputField
    /// or a TMP_InputField. Hyphandler successor to <see cref="Legacy.InputFieldTextChanged"/>.
    /// </summary>
    [EventHandlerInfo("UI",
                      "InputFieldTextChanged",
                      "Executes this block when an input field's text changes.")]
    [Serializable]
    public class InputFieldTextChanged : SingleTargetUiHyphandler
    {
        [Tooltip("Optional. String variable that gets the new text before the Block executes.")]
        [ContentTypeConstraint(typeof(string))]
        [SerializeField] protected internal VariableReference _output = new VariableReference();

        public virtual VariableReference Output => _output;

        protected override string RequiredControlName => "an InputField or TMP_InputField";

        protected override bool TryStartListening()
        {
            _subscribedTo = FindValueChangedEvent();
            _subscribedTo?.AddListener(OnTextChanged);
            return _subscribedTo != null;
        }

        private UnityEvent<string> FindValueChangedEvent()
        {
            InputField uguiField = FindOnTarget<InputField>();
            if (uguiField != null)
            {
                return uguiField.onValueChanged;
            }

            TMP_InputField tmpField = FindOnTarget<TMP_InputField>();
            return tmpField != null ?
                tmpField.onValueChanged :
                null;
        }

        [NonSerialized] private UnityEvent<string> _subscribedTo;

        protected override void StopListening()
        {
            _subscribedTo?.RemoveListener(OnTextChanged);
            _subscribedTo = null;
        }

        protected virtual void OnTextChanged(string newText)
        {
            if (_output.Variable != null)
            {
                _output.SetValue(newText);
            }

            ExecuteBlock();
        }
    }
}
