using System;
using AtMycelia.Events;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the desired OnTransform related message is received by the
    /// watched object. Hyphandler successor to <see cref="Legacy.TransformChanged"/>.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Transform",
                      "The block will execute when the desired OnTransform " +
                      "related message for the watched object is received.")]
    [Serializable]
    public class TransformChanged : WatchingHyphandler<TransformEventNotifier>
    {
        // Values match the legacy handler's, so its data can be carried over as is
        [Flags]
        public enum TransformMessageFlags
        {
            OnTransformChildrenChanged = 1 << 0,
            OnTransformParentChanged = 1 << 1,
        }

        [Tooltip("Which of the OnTransformChanged messages to trigger on.")]
        [SerializeField]
        [EnumFlag("Fire On")]
        protected internal TransformMessageFlags _fireOn = TransformMessageFlags.OnTransformChildrenChanged |
            TransformMessageFlags.OnTransformParentChanged;

        public virtual TransformMessageFlags FireOn
        {
            get => _fireOn;
            set => _fireOn = value;
        }

        protected override void Subscribe(TransformEventNotifier notifier)
        {
            notifier.ChildrenChanged += OnChildrenChanged;
            notifier.ParentChanged += OnParentChanged;
        }

        protected override void Unsubscribe(TransformEventNotifier notifier)
        {
            notifier.ChildrenChanged -= OnChildrenChanged;
            notifier.ParentChanged -= OnParentChanged;
        }

        private void OnChildrenChanged() => Respond(TransformMessageFlags.OnTransformChildrenChanged);

        protected virtual void Respond(TransformMessageFlags message)
        {
            if ((_fireOn & message) != 0 && CanRespond)
            {
                ExecuteBlock();
            }
        }

        private void OnParentChanged() => Respond(TransformMessageFlags.OnTransformParentChanged);

        public override string GetSummary()
        {
            return _fireOn == 0 ?
                "Error: no transform message chosen." :
                SummaryFor(_fireOn.ToString());
        }
    }
}
