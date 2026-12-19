using System;
using AtMycelia.Events;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the desired OnMouse* message is received by the watched
    /// object, which needs a collider under the cursor for Unity to send them.
    /// Hyphandler successor to <see cref="Legacy.Mouse"/>.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Mouse",
                      "The block will execute when the desired OnMouse* " +
                      "message for the watched object is received.")]
    [Serializable]
    public class Mouse : WatchingHyphandler<MouseEventNotifier>
    {
        // Values match the legacy handler's, so its data can be carried over as is
        [Flags]
        public enum MouseMessageFlags
        {
            OnMouseDown = 1 << 0,
            OnMouseDrag = 1 << 1,
            OnMouseEnter = 1 << 2,
            OnMouseExit = 1 << 3,
            OnMouseOver = 1 << 4,
            OnMouseUp = 1 << 5,
            OnMouseUpAsButton = 1 << 6,
        }

        [Tooltip("Which of the Mouse messages to trigger on.")]
        [SerializeField]
        [EnumFlag("Fire On")]
        protected internal MouseMessageFlags _fireOn = MouseMessageFlags.OnMouseUpAsButton;

        public virtual MouseMessageFlags FireOn
        {
            get => _fireOn;
            set => _fireOn = value;
        }

        protected override void Subscribe(MouseEventNotifier notifier)
        {
            notifier.MouseDown += OnMouseDown;
            notifier.MouseDrag += OnMouseDrag;
            notifier.MouseEnter += OnMouseEnter;
            notifier.MouseExit += OnMouseExit;
            notifier.MouseOver += OnMouseOver;
            notifier.MouseUp += OnMouseUp;
            notifier.MouseUpAsButton += OnMouseUpAsButton;
        }

        protected override void Unsubscribe(MouseEventNotifier notifier)
        {
            notifier.MouseDown -= OnMouseDown;
            notifier.MouseDrag -= OnMouseDrag;
            notifier.MouseEnter -= OnMouseEnter;
            notifier.MouseExit -= OnMouseExit;
            notifier.MouseOver -= OnMouseOver;
            notifier.MouseUp -= OnMouseUp;
            notifier.MouseUpAsButton -= OnMouseUpAsButton;
        }

        private void OnMouseDown() => Respond(MouseMessageFlags.OnMouseDown);

        protected virtual void Respond(MouseMessageFlags message)
        {
            if ((_fireOn & message) != 0 && CanRespond)
            {
                ExecuteBlock();
            }
        }

        private void OnMouseDrag() => Respond(MouseMessageFlags.OnMouseDrag);

        private void OnMouseEnter() => Respond(MouseMessageFlags.OnMouseEnter);

        private void OnMouseExit() => Respond(MouseMessageFlags.OnMouseExit);

        private void OnMouseOver() => Respond(MouseMessageFlags.OnMouseOver);

        private void OnMouseUp() => Respond(MouseMessageFlags.OnMouseUp);

        private void OnMouseUpAsButton() => Respond(MouseMessageFlags.OnMouseUpAsButton);

        public override string GetSummary()
        {
            if (_fireOn == 0)
            {
                return "Error: no mouse message chosen.";
            }

            return SummaryFor(_fireOn.ToString());
        }
    }
}
