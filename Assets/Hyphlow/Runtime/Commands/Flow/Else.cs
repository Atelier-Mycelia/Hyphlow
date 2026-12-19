using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Marks the start of a command block to be executed when the preceding If statement is False.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Else",
                 "Marks the start of a command block to be executed when the preceding If statement is False.",
                 priority: 1)]
    public class Else : Hyphommand
    {
        public override void OnEnter()
        {
            base.OnEnter();
            End matchingEnd = ConditionHyphommand.FindMatchingEndCommand(this);
            if (matchingEnd != null)
            {
                int withWhateverIsNext = matchingEnd.CommandIndex + 1;
                Continue(withWhateverIsNext);
                return;
            }

            _logMessage = $"No matching End Command found for Else Command at " +
            $"index {CommandIndex}.";
            Debug.LogError(_logMessage);
            OnExit();
            ParentBlock.Stop();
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
    }
}
