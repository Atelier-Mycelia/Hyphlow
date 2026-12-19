using UnityEngine;
using UnityEngine.Serialization;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// The block will execute when the specified message is received from a Send Message command.
    /// </summary>
    [EventHandlerInfo("Scene",
                      "Message Received",
                      "The block will execute when the specified message is received from a Send Message command.",
                      showInMenu: false)]
    [AddComponentMenu("")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.MessageReceived))]
    public class MessageReceived : EventHandler 
    {
        [Tooltip("Fungus message to listen for")]
        [SerializeField]
        protected StringData _message = new StringData(string.Empty);


        [FormerlySerializedAs("message")]
        [HideInInspector]
        [SerializeField] protected string _oldMessage = "";

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            // Done first, so that the literal it may still be holding can't overwrite
            // the older message below
            _message.CarryLegacyData();
            if (!string.IsNullOrEmpty(_oldMessage))
            {
                _message.Value = _oldMessage;
                _oldMessage = "";
            }
        }
        
#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.MessageReceived)successor;
            next._message = _message;
        }
#endif

        #region Public members

        /// <summary>
        /// Called from Flowchart when a message is sent.
        /// </summary>
        /// <param name="message">Message.</param>
        public void OnSendFungusMessage(string message)
        {
            if (this._message.Value == message)
            {
                ExecuteBlock();
            }
        }

        public override string GetSummary()
        {
            return _message.Value;
        }

        #endregion
    }
}