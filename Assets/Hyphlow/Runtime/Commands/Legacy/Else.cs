using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Marks the start of a command block to be executed when the preceding If statement is False.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Else))]
    [CommandInfo("Flow", 
                 "Else", 
                 "Marks the start of a command block to be executed when the preceding If statement is False.", VisibleToUser = false)]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Else : Command
    {
        #region Public members

        public override void OnEnter()
        {
            // Find the next End command at the same indent level as this Else command
            var matchingEnd = Condition.FindMatchingEndCommand(this);
            if (matchingEnd != null)
            {
                // Execute command immediately after the EndIf command
                Continue(matchingEnd.CommandIndex + 1);
            }
            else
            {
                // No End command found
                string errorMessage = $"No matching End Command found for Else Command at index {CommandIndex}.";
                Debug.LogError(errorMessage, this);
                OnExit();
                ParentBlock.Stop();
            }
        }

        public override bool OpenBlock()
        {
            return true;
        }

        public override bool CloseBlock()
        {
            return true;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.ConditionalLogic;
        }

        #endregion
    }
}
