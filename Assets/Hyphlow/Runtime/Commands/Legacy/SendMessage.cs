using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Sends a message to either the owner Flowchart or all Flowcharts in the scene. Blocks can listen for this message using a Message Received event handler.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.SendMessage))]
    [CommandInfo("Flow", 
                 "Send Message", 
                 "Sends a message to either the owner Flowchart or all Flowcharts in the scene." +
        "Blocks can listen for this message using a Message Received event handler.", VisibleToUser = false)]
    [AddComponentMenu("")]
    [ExecuteInEditMode]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class SendMessage : Command
    {
        [Tooltip("Target flowchart(s) to send the message to")]
        [SerializeField] [FormerlySerializedAs("messageTarget")]
protected MessageTarget messageTarget;

        [Tooltip("Name of the message to send")]
        [SerializeField] protected StringData _message = new StringData("");

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_message);
        }

        #region Public members

        public override void OnEnter()
        {
            if (_message.Value.Length == 0)
            {
                Continue();
                return;
            }

            Legacy.MessageReceived[] receivers = null;
            if (messageTarget == MessageTarget.SameFlowchart)
            {
                receivers = GetComponents<Legacy.MessageReceived>();
            }
            else
            {
            #if UNITY_6000
                receivers = GameObject.FindObjectsByType<Legacy.MessageReceived>(FindObjectsSortMode.None);
            #else
                receivers = GameObject.FindObjectsOfType<Legacy.MessageReceived>();
            #endif
            }

            if (receivers != null)
            {
                for (int i = 0; i < receivers.Length; i++)
                {
                    var receiver = receivers[i];
                    receiver.OnSendFungusMessage(_message.Value);
                }
            }

            // Reaches the Message Received Hyphandlers; the loop above covers the legacy components
            FlowchartSignals.MessageSent?.Invoke(GetFlowchart(), messageTarget, _message.Value);

            Continue();
        }

        public override string GetSummary()
        {
            if (_message.Value.Length == 0)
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

        #endregion

        #region Backwards compatibility

        [HideInInspector] [FormerlySerializedAs("message")] public string messageOLD = "";

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (messageOLD != "")
            {
                _message.Value = messageOLD;
                messageOLD = "";
            }
        }

        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.SendMessage)successor;
            next._messageTarget = messageTarget;
            next._message = _message;
        }
#endif
    }
}