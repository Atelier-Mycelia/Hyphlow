using UnityEngine.Serialization;
using UnityEngine;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// The block will execute when the desired OnMouse* message for the monobehaviour is received
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Mouse",
                      "The block will execute when the desired OnMouse* " +
                      "message for the Monobehaviour is received.",
                      showInMenu: false)]
    [AddComponentMenu("")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Mouse))]
    public class Mouse : EventHandler
    {

        [System.Flags]
        public enum MouseMessageFlags
        {
            OnMouseDown     = 1 << 0,
            OnMouseDrag     = 1 << 1,
            OnMouseEnter    = 1 << 2,
            OnMouseExit     = 1 << 3,
            OnMouseOver     = 1 << 4,
            OnMouseUp       = 1 << 5,
            OnMouseUpAsButton = 1 << 6,
        }

        [Tooltip("Which of the Mouse messages to trigger on.")]
        [SerializeField]
        [EnumFlag]
[FormerlySerializedAs("FireOn")]
        protected MouseMessageFlags FireOn = MouseMessageFlags.OnMouseUpAsButton;

        private void OnMouseDown()
        {
            HandleTriggering(MouseMessageFlags.OnMouseDown);
        }

        private void OnMouseDrag()
        {
            HandleTriggering(MouseMessageFlags.OnMouseDrag);
        }

        private void OnMouseEnter()
        {
            HandleTriggering(MouseMessageFlags.OnMouseEnter);
        }

        private void OnMouseExit()
        {
            HandleTriggering(MouseMessageFlags.OnMouseExit);
        }

        private void OnMouseOver()
        {
            HandleTriggering(MouseMessageFlags.OnMouseOver);
        }

        private void OnMouseUp()
        {
            HandleTriggering(MouseMessageFlags.OnMouseUp);
        }

        private void OnMouseUpAsButton()
        {
            HandleTriggering(MouseMessageFlags.OnMouseUpAsButton);
        }

        private void HandleTriggering(MouseMessageFlags from)
        {
            if((from & FireOn) != 0)
            {
                ExecuteBlock();
            }
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Mouse)successor;
            next._fireOn = (AtMycelia.Hyphlow.Mouse.MouseMessageFlags)(int)FireOn;
        }
#endif
    }
}
