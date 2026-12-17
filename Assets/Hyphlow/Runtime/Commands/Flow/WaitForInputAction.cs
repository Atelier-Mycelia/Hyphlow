#if ENABLE_INPUT_SYSTEM

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Waits for a duration, but continues early if any configured InputAction is performed.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Wait For Input Action",
                 "Waits for a period of time before executing the next command, or finishes early " +
                 "if any specified Input Action is performed.",
                 priority: 1)]
    public class WaitForInputAction : Wait
    {
        [Tooltip("Objects expected to be InputActionReference instances (directly or via ObjectVariables).")]
        [SerializeField] protected internal List<ObjectData> _inputActionRefs =
            new List<ObjectData>() { new ObjectData() };

        [Tooltip("If true, enables an action while waiting when it is currently disabled.")]
        [SerializeField] protected internal BooleanData _enableActionIfNeeded = new BooleanData(true);

        [NonSerialized] protected readonly List<InputAction> _subscribedActions = new List<InputAction>();
        [NonSerialized] protected readonly HashSet<InputAction> _actionsEnabledForWait = new HashSet<InputAction>();

        [NonSerialized] protected bool _completed;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            EnsureInputActionRefList();

            for (int i = 0; i < _inputActionRefs.Count; i++)
            {
                _variableDataCache.Add(_inputActionRefs[i]);
            }

            _variableDataCache.Add(_enableActionIfNeeded);
        }

        protected virtual void EnsureInputActionRefList()
        {
            _inputActionRefs ??= new List<ObjectData>();
            if (_inputActionRefs.Count == 0)
            {
                _inputActionRefs.Add(new ObjectData());
            }

            for (int i = 0; i < _inputActionRefs.Count; i++)
            {
                _inputActionRefs[i] ??= new ObjectData();
            }
        }

        public override void OnEnter()
        {
            _completed = false;
            CleanupInputActionSubs();
            TrySubscribeToInputActions();
            base.OnEnter();
        }

        protected virtual void CleanupInputActionSubs()
        {
            for (int i = 0; i < _subscribedActions.Count; i++)
            {
                InputAction action = _subscribedActions[i];
                if (action == null)
                {
                    continue;
                }

                action.performed -= OnInputActionPerformed;

                if (_actionsEnabledForWait.Contains(action))
                {
                    action.Disable();
                }
            }

            _subscribedActions.Clear();
            _actionsEnabledForWait.Clear();
        }

        protected virtual void TrySubscribeToInputActions()
        {
            EnsureInputActionRefList();

            for (int i = 0; i < _inputActionRefs.Count; i++)
            {
                InputAction action = FindAction(_inputActionRefs[i], i);
                if (action == null || _subscribedActions.Contains(action))
                {
                    continue;
                }

                if (_enableActionIfNeeded.Value && !action.enabled)
                {
                    action.Enable();
                    _actionsEnabledForWait.Add(action);
                }

                action.performed += OnInputActionPerformed;
                _subscribedActions.Add(action);
            }
        }

        private InputAction FindAction(ObjectData inputActionData, int index)
        {
            if (inputActionData.Value == null)
            {
                return null;
            }

            var inputActionReference = inputActionData.Value as InputActionReference;
            if (inputActionReference == null)
            {
                _logMessage = $"{LocationIdentifier}: the entry at index {index} is not an " +
                    "InputActionReference.";
                Debug.LogError(_logMessage);
                return null;
            }

            if (inputActionReference.action == null)
            {
                _logMessage = $"{LocationIdentifier}: the InputActionReference at index {index} " +
                    "has no action set.";
                Debug.LogWarning(_logMessage);
            }

            return inputActionReference.action;
        }

        protected virtual void OnInputActionPerformed(InputAction.CallbackContext callbackContext)
        {
            string actionName = callbackContext.action != null ?
                callbackContext.action.name :
                "<unknown>";
            _logMessage = $"{LocationIdentifier}: received input from action {actionName}, " +
                "finishing the wait early.";
            Debug.Log(_logMessage);

            CancelWait();
            OnWaitComplete();
        }

        protected override void OnWaitComplete()
        {
            if (_completed)
            {
                return;
            }

            _completed = true;
            CleanupInputActionSubs();
            base.OnWaitComplete();
        }

        public override void OnStopExecuting()
        {
            base.OnStopExecuting();
            CleanupInputActionSubs();
            _completed = false;
        }

        public override string GetSummary()
        {
            string waitSummary = base.GetSummary();
            int configuredActionCount = 0;

            EnsureInputActionRefList();
            for (int i = 0; i < _inputActionRefs.Count; i++)
            {
                var inputActionReference = _inputActionRefs[i].Value as InputActionReference;
                if (inputActionReference?.action != null)
                {
                    configuredActionCount++;
                }
            }

            return configuredActionCount > 0 ?
                $"{waitSummary} or any of {configuredActionCount} input action(s)" :
                $"{waitSummary} (no input actions)";
        }

        public override bool HasReference(IVariable variable)
        {
            for (int i = 0; i < _inputActionRefs.Count; i++)
            {
                if (ReferenceEquals(_inputActionRefs[i]?.VarRef, variable))
                {
                    return true;
                }
            }

            return ReferenceEquals(_enableActionIfNeeded.VarRef, variable) ||
                base.HasReference(variable);
        }
    }
}

#endif
