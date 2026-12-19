using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Store Input.GetKey in a variable. Supports an optional Negative key input. A negative
    /// value will be overridden by a positive one, they do not add.
    /// </summary>
    [Serializable]
    [CommandInfo("Input",
                 "GetKey",
                 "Store Input.GetKey in a variable. Supports an optional Negative key input. A " +
                 "negative value will be overridden by a positive one, they do not add.",
                 priority: 1)]
    public class GetKey : Hyphommand
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum InputKeyQueryType
        {
            Down,
            Up,
            State
        }

        [SerializeField] protected internal KeyCode _keyCode = KeyCode.None;

        [Tooltip("Optional, secondary or negative keycode. For booleans will also set to true, " +
            "for int and float will set to -1.")]
        [SerializeField] protected internal KeyCode _keyCodeNegative = KeyCode.None;

        [Tooltip("Only used if KeyCode is KeyCode.None, expects a name of the key to use.")]
        [SerializeField] protected internal StringData _keyCodeName = new StringData(string.Empty);

        [Tooltip("Optional, secondary or negative keycode. For booleans will also set to true, " +
            "for int and float will set to -1. Only used if KeyCode is KeyCode.None, expects " +
            "a name of the key to use.")]
        [SerializeField] protected internal StringData _keyCodeNameNegative = new StringData(string.Empty);

        [Tooltip("Do we want an Input.GetKeyDown, GetKeyUp or GetKey")]
        [SerializeField] protected internal InputKeyQueryType _keyQueryType = InputKeyQueryType.State;

        [Tooltip("Will store true or false or 0 or 1 depending on type. Sets true or -1 for negative key values.")]
        [ContentTypeConstraint(typeof(int), typeof(float), typeof(bool))]
        [SerializeField] protected internal VariableReference _outValue = new VariableReference();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_keyCodeName);
            _variableDataCache.Add(_keyCodeNameNegative);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_outValue.Variable == null)
            {
                Debug.LogError($"{LocationIdentifier}: GetKey has no variable set to store the result.");
                Continue();
                return;
            }

            int valueToSet = 0;
            if (_keyCodeNegative != KeyCode.None)
            {
                DoKeyCode(_keyCodeNegative, -1, ref valueToSet);
            }
            else if (!string.IsNullOrEmpty(_keyCodeNameNegative.Value))
            {
                DoKeyName(_keyCodeNameNegative.Value, -1, ref valueToSet);
            }

            // The positive key goes last, so it wins over the negative one
            if (_keyCode != KeyCode.None)
            {
                DoKeyCode(_keyCode, 1, ref valueToSet);
            }
            else if (!string.IsNullOrEmpty(_keyCodeName.Value))
            {
                DoKeyName(_keyCodeName.Value, 1, ref valueToSet);
            }

            _outValue.SetValue(valueToSet);

            Continue();
        }

        private void DoKeyCode(KeyCode key, int valueIfPressed, ref int valueToSet)
        {
            if (IsPressed(Input.GetKeyDown(key), Input.GetKeyUp(key), Input.GetKey(key)))
            {
                valueToSet = valueIfPressed;
            }
        }

        private void DoKeyName(string key, int valueIfPressed, ref int valueToSet)
        {
            if (IsPressed(Input.GetKeyDown(key), Input.GetKeyUp(key), Input.GetKey(key)))
            {
                valueToSet = valueIfPressed;
            }
        }

        private bool IsPressed(bool down, bool up, bool state)
        {
            switch (_keyQueryType)
            {
                case InputKeyQueryType.Down: return down;
                case InputKeyQueryType.Up: return up;
                case InputKeyQueryType.State: return state;
                default: return false;
            }
        }

        public override string GetSummary()
        {
            if (_outValue.Variable == null)
            {
                return "Error: no outvalue set";
            }

            string keyCodeStr = _keyCode != KeyCode.None ? _keyCode.ToString() : _keyCodeName.Value;
            return $"{keyCodeStr} in {_outValue.VarKey}";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_keyCodeName.VarRef, variable) ||
                ReferenceEquals(_keyCodeNameNegative.VarRef, variable) ||
                ReferenceEquals(_outValue.Variable, variable) ||
                base.HasReference(variable);
        }
    }
}
