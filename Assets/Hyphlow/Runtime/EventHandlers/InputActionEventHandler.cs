#if ENABLE_INPUT_SYSTEM

using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Execute a block when a targeted InputAction is performed. Optionally reads the value from
    /// the action. Hyphandler successor to <see cref="Legacy.InputActionEventHandler"/>.
    /// Enables the action when subscribing to it.
    /// </summary>
    [EventHandlerInfo("Input",
                      "Input Action",
                      "Execute a block when a targeted InputAction is performed. " +
                      "Optionally reads the value from the action.")]
    [Serializable]
    public class InputActionEventHandler : Hyphandler
    {
        [SerializeField] protected internal InputActionReference _inputAction;

        [Tooltip("Optional. Variable that gets the action's value before the Block executes.")]
        [SerializeField] protected internal VariableReference _output = new VariableReference();

        public virtual InputActionReference InputAction
        {
            get => _inputAction;
            set
            {
                bool wasEnabled = IsEnabled;
                Disable();
                _inputAction = value;
                if (wasEnabled)
                {
                    Enable();
                }
            }
        }

        public virtual VariableReference Output => _output;

        protected override void SetSubs(bool on)
        {
            base.SetSubs(on);

            // Unsubscribes from the remembered action, since the field may have changed
            if (_subscribedTo != null)
            {
                _subscribedTo.performed -= OnPerformed;
                _subscribedTo = null;
            }

            if (!on)
            {
                return;
            }

            _subscribedTo = _inputAction != null ?
                _inputAction.action :
                null;
            if (_subscribedTo != null)
            {
                _subscribedTo.performed += OnPerformed;
                // Never disabled again here, since others may be relying on the same action
                _subscribedTo.Enable();
            }
            else if (Application.isPlaying)
            {
                string logMessage = $"{nameof(InputActionEventHandler)}: missing InputAction on Block " +
                    $"{ParentBlock.BlockName}.";
                Debug.LogError(logMessage, ParentFlowchart);
            }
        }

        [NonSerialized] private InputAction _subscribedTo;

        protected virtual void OnPerformed(InputAction.CallbackContext context)
        {
            if (!CanRespond)
            {
                return;
            }

            if (_output.Variable != null)
            {
                var valueRead = context.ReadValueAsObject();
                _output.SetValue(valueRead);
            }

            ExecuteBlock();
        }

        public override string GetSummary()
        {
            InputAction action = _inputAction != null ?
                _inputAction.action :
                null;
            return action != null ?
                action.name :
                "Error: no InputAction set";
        }
    }
}

#endif
