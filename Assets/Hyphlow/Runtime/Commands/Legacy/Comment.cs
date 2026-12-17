using UnityEngine;

using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Use comments to record design notes and reminders about your game.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Comment))]
    [CommandInfo("", 
                 "Comment", 
                 "Use comments to record design notes and reminders about your game.", VisibleToUser = false)]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Comment : Command
    {   
        [Tooltip("Name of Commenter")]
        [FormerlySerializedAs("commenterName")]
        [SerializeField] protected string _commenterName = "";

        [Tooltip("Text to display for this comment")]
        [FormerlySerializedAs("commentText")]
        [TextArea(2,4)]
        [SerializeField] protected string _commentText = "";

        public override bool SkipExecution => true;

        #region Public members

        public override void OnEnter()
        {
            Continue();
        }

        public override string GetSummary()
        {
            if (_commenterName != "")
            {
                return _commenterName + ": " + _commentText;
            }
            return _commentText;
        }

        public override Color GetButtonColor()
        {
            return new Color32(220, 220, 220, 255);
        }

        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Comment)successor;
            next._commenterName = _commenterName;
            next._commentText = _commentText;
        }
#endif
    }
}
