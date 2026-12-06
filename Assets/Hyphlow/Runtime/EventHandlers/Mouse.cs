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
    public class Mouse : Hyphandler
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
        protected MouseMessageFlags _fireOn = MouseMessageFlags.OnMouseUpAsButton;

        [Tooltip("The object to watch. If left empty, the Flowchart's GameObject is watched.")]
        [ContentTypeConstraint(typeof(GameObject), typeof(Transform), typeof(Component))]
        [SerializeField] protected AnyVariableData _toWatch = new AnyVariableData();

        public virtual MouseMessageFlags FireOn
        {
            get => _fireOn;
            set => _fireOn = value;
        }

        public virtual AnyVariableData ToWatch => _toWatch;

        /// <summary>
        /// The watched object is looked up when subscribing, so call this after changing it (or
        /// the value of the variable it uses) to move the subscription over right away.
        /// </summary>
        public virtual void RefreshSubscription()
        {
            if (IsEnabled)
            {
                Disable();
                Enable();
            }
        }

        protected override void SetSubs(bool on)
        {
            base.SetSubs(on);

            // Unsubscribes from the remembered notifier, since the watched object may have changed
            if (_notifier != null)
            {
                Unsubscribe(_notifier);
                _notifier = null;
            }

            if (!on)
            {
                return;
            }

            GameObject watched = HolderOf(_toWatch.BoxedValue);
            if (watched == null)
            {
                watched = HostGameObject;
            }

            _notifier = watched.GetOrAddComponent<MouseEventNotifier>();
            Subscribe(_notifier);
        }

        [NonSerialized] private MouseEventNotifier _notifier;

        private void Subscribe(MouseEventNotifier notifier)
        {
            notifier.MouseDown += OnMouseDown;
            notifier.MouseDrag += OnMouseDrag;
            notifier.MouseEnter += OnMouseEnter;
            notifier.MouseExit += OnMouseExit;
            notifier.MouseOver += OnMouseOver;
            notifier.MouseUp += OnMouseUp;
            notifier.MouseUpAsButton += OnMouseUpAsButton;
        }

        private void Unsubscribe(MouseEventNotifier notifier)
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

            string watchedName = NameOf(_toWatch);
            return watchedName == null ?
                _fireOn.ToString() :
                $"{_fireOn}: {watchedName}";
        }
    }
}
