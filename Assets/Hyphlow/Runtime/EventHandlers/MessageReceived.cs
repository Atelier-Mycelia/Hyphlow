using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the specified message is received from a Send Message command.
    /// Hyphandler successor to <see cref="Legacy.MessageReceived"/>.
    /// </summary>
    [EventHandlerInfo("Scene",
                      "Message Received",
                      "The block will execute when the specified message is received from a Send Message command.")]
    [Serializable]
    public class MessageReceived : Hyphandler
    {
        [Tooltip("Message to listen for")]
        [SerializeField]
        protected internal StringData _message = new StringData(string.Empty);

        public virtual StringData Message => _message;

        protected override void SetSubs(bool on)
        {
            base.SetSubs(on);
            FlowchartSignals.MessageSent -= OnMessageSent;

            if (on)
            {
                FlowchartSignals.MessageSent += OnMessageSent;
            }
        }

        private void OnMessageSent(Flowchart sender, MessageTarget target, string message)
        {
            // Same Flowchart means the one holding this handler's Block, like the legacy
            // handler's lookup on the sender's GameObject
            bool forUs = target == MessageTarget.AllFlowcharts || sender == ParentFlowchart;
            if (forUs && CanRespond && _message.Value == message)
            {
                ExecuteBlock();
            }
        }

        public override string GetSummary()
        {
            return _message.Value;
        }
    }
}
