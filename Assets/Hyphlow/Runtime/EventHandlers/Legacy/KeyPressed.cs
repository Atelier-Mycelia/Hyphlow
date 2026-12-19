using UnityEngine.Serialization;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Key press modes supported by Key Pressed event handler.
    /// </summary>
    public enum KeyPressType
    {
        /// <summary> Execute once when the key is pressed down. </summary>
        KeyDown,
        /// <summary> Execute once when the key is released </summary>
        KeyUp,
        /// <summary> Execute once per frame when key is held down. </summary>
        KeyRepeat
    }
}

// The enum above stays in the main namespace, since the Hyphandler version will use it too
namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// The block will execute when a key press event occurs.
    /// </summary>
    [EventHandlerInfo("Input",
                      "Key Pressed",
                      "The block will execute when a key press event occurs.",
                      showInMenu: false)]
    [AddComponentMenu("")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.KeyPressed))]
    public class KeyPressed : EventHandler
    {
        [Tooltip("The type of keypress to activate on")]
        [SerializeField] [FormerlySerializedAs("keyPressType")]
protected KeyPressType keyPressType;

        [Tooltip("Keycode of the key to activate on")]
        [SerializeField] [FormerlySerializedAs("keyCode")]
protected KeyCode keyCode;

        protected virtual void Update()
        {
            switch (keyPressType)
            {
            case KeyPressType.KeyDown:
                if (Input.GetKeyDown(keyCode))
                {
                    ExecuteBlock();
                }
                break;
            case KeyPressType.KeyUp:
                if (Input.GetKeyUp(keyCode))
                {
                    ExecuteBlock();
                }
                break;
            case KeyPressType.KeyRepeat:
                if (Input.GetKey(keyCode))
                {
                    ExecuteBlock();
                }
                break;
            }
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.KeyPressed)successor;
            next._keyPressType = keyPressType;
            next._keyCode = keyCode;
        }
#endif
    }
}