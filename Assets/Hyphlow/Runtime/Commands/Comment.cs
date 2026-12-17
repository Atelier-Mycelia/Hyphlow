using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Use comments to record design notes and reminders about your game.
    /// </summary>
    [Serializable]
    [CommandInfo("",
                 "Comment",
                 "Use comments to record design notes and reminders about your game.",
                 priority: 1)]
    public class Comment : Hyphommand
    {
        [Tooltip("Name of Commenter")]
        [SerializeField] protected internal string _commenterName = "";

        [Tooltip("Text to display for this comment")]
        [TextArea(2, 4)]
        [SerializeField] protected internal string _commentText = "";

        public override bool SkipExecution => true;

        public override void OnEnter()
        {
            base.OnEnter();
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
    }
}
