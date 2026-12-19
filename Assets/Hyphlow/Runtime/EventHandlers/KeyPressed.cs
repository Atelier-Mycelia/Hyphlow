using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when a key press event occurs. Hyphandler successor to
    /// <see cref="Legacy.KeyPressed"/>.
    /// </summary>
    [EventHandlerInfo("Input",
                      "Key Pressed",
                      "The block will execute when a key press event occurs.")]
    [Serializable]
    public class KeyPressed : Hyphandler
    {
        [Tooltip("The type of keypress to activate on")]
        [SerializeField] protected internal KeyPressType _keyPressType;

        [Tooltip("Keycode of the key to activate on")]
        [SerializeField] protected internal KeyCode _keyCode;

        public virtual KeyPressType PressType
        {
            get => _keyPressType;
            set => _keyPressType = value;
        }

        public virtual KeyCode Key
        {
            get => _keyCode;
            set => _keyCode = value;
        }

        protected override void SetSubs(bool on)
        {
            base.SetSubs(on);
            TickSignals.Updated -= OnUpdate;

            if (on)
            {
                TickSignals.Updated += OnUpdate;
#if !ENABLE_LEGACY_INPUT_MANAGER
                Debug.LogError("The Key Pressed event handler needs the old Input Manager, which " +
                    "is turned off in Player Settings. Use an Input Action handler instead.",
                    ParentFlowchart);
#endif
            }
        }

        protected virtual void OnUpdate()
        {
            if (CanRespond && IsKeyActive())
            {
                ExecuteBlock();
            }
        }

        protected virtual bool IsKeyActive()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            switch (_keyPressType)
            {
                case KeyPressType.KeyDown:
                    return Input.GetKeyDown(_keyCode);
                case KeyPressType.KeyUp:
                    return Input.GetKeyUp(_keyCode);
                case KeyPressType.KeyRepeat:
                    return Input.GetKey(_keyCode);
            }
#endif
            return false;
        }

        public override string GetSummary()
        {
            return _keyCode == KeyCode.None ?
                "Error: no key set." :
                $"{_keyPressType}: {_keyCode}";
        }
    }
}
