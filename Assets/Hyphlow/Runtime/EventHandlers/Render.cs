using System;
using AtMycelia.Events;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the desired rendering related message is received by the
    /// watched object, which needs a Renderer for Unity to send them. Hyphandler successor to
    /// <see cref="Legacy.Render"/>.
    /// </summary>
    /// <remarks>
    /// Doesn't have the legacy OnPreCull, OnPreRender and OnPostRender, which Unity only sends
    /// to Cameras in the Built-in render pipeline.
    /// </remarks>
    [EventHandlerInfo("MonoBehaviour",
                      "Render",
                      "The block will execute when the desired rendering related " +
                      "message for the watched object is received.")]
    [Serializable]
    public class Render : WatchingHyphandler<RenderEventNotifier>
    {
        // Values match the legacy handler's, so its data can be carried over as is. The legacy
        // OnPostRender, OnPreCull and OnPreRender (bits 0 to 2) are left out on purpose.
        [Flags]
        public enum RenderMessageFlags
        {
            OnRenderObject = 1 << 4,
            OnWillRenderObject = 1 << 5,
            OnBecameInvisible = 1 << 6,
            OnBecameVisible = 1 << 7,
        }

        [Tooltip("Which of the Rendering messages to trigger on.")]
        [SerializeField]
        [EnumFlag("Fire On")]
        protected internal RenderMessageFlags _fireOn = RenderMessageFlags.OnWillRenderObject;

        public virtual RenderMessageFlags FireOn
        {
            get => _fireOn;
            set => _fireOn = value;
        }

        protected override void Subscribe(RenderEventNotifier notifier)
        {
            notifier.RenderObject += OnRenderObject;
            notifier.WillRenderObject += OnWillRenderObject;
            notifier.BecameInvisible += OnBecameInvisible;
            notifier.BecameVisible += OnBecameVisible;
        }

        protected override void Unsubscribe(RenderEventNotifier notifier)
        {
            notifier.RenderObject -= OnRenderObject;
            notifier.WillRenderObject -= OnWillRenderObject;
            notifier.BecameInvisible -= OnBecameInvisible;
            notifier.BecameVisible -= OnBecameVisible;
        }

        private void OnRenderObject() => Respond(RenderMessageFlags.OnRenderObject);

        protected virtual void Respond(RenderMessageFlags message)
        {
            if ((_fireOn & message) != 0 && CanRespond)
            {
                ExecuteBlock();
            }
        }

        private void OnWillRenderObject() => Respond(RenderMessageFlags.OnWillRenderObject);

        private void OnBecameInvisible() => Respond(RenderMessageFlags.OnBecameInvisible);

        private void OnBecameVisible() => Respond(RenderMessageFlags.OnBecameVisible);

        public override string GetSummary()
        {
            return _fireOn == 0 ?
                "Error: no render message chosen." :
                SummaryFor(_fireOn.ToString());
        }
    }
}
