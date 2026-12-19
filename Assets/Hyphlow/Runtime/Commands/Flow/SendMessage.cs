using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Supported target types for messages.
    /// </summary>
    public enum MessageTarget
    {
        /// <summary>
        /// Send message to the Flowchart containing the SendMessage command.
        /// </summary>
        SameFlowchart,
        /// <summary>
        /// Broadcast message to all Flowcharts.
        /// </summary>
        AllFlowcharts
    }

    /// <summary>
    /// Sends a message to either the owner Flowchart or all Flowcharts in the scene. Blocks can
    /// listen for this message using a Message Received event handler.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Send Message",
                 "Sends a message to either the owner Flowchart or all Flowcharts in the scene. " +
                 "Blocks can listen for this message using a Message Received event handler.",
                 priority: 1)]
    public class SendMessage : Hyphommand
    {
        [Tooltip("Target flowchart(s) to send the message to")]
        [SerializeField] protected internal MessageTarget _messageTarget;

        [Tooltip("Name of the message to send")]
        [SerializeField] protected internal StringData _message = new StringData("");

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_message);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (string.IsNullOrEmpty(_message.Value))
            {
                Continue();
                return;
            }

            Flowchart flowchart = GetFlowchart();

            // Message Received Hyphandlers listen to this signal
            FlowchartSignals.MessageSent?.Invoke(flowchart, _messageTarget, _message.Value);

            // The old Message Received components still need calling directly
            foreach (Legacy.MessageReceived receiver in FindLegacyReceivers(flowchart))
            {
                receiver.OnSendFungusMessage(_message.Value);
            }

            Continue();
        }

        private Legacy.MessageReceived[] FindLegacyReceivers(Flowchart flowchart)
        {
            if (_messageTarget == MessageTarget.SameFlowchart)
            {
                return flowchart != null ?
                    flowchart.GetComponents<Legacy.MessageReceived>() :
                    new Legacy.MessageReceived[0];
            }

#if UNITY_6000
            return UnityEngine.Object.FindObjectsByType<Legacy.MessageReceived>(FindObjectsSortMode.None);
#else
            return UnityEngine.Object.FindObjectsOfType<Legacy.MessageReceived>();
#endif
        }

        public override string GetSummary()
        {
            if (string.IsNullOrEmpty(_message.Value))
            {
                return "Error: No message specified";
            }

            return _message.Value;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_message.VarRef, variable) || base.HasReference(variable);
        }
    }
}
