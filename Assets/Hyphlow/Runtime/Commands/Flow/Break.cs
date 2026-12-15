using System;
using System.Collections.Generic;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Force a loop to terminate immediately.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Break",
                 "Force a loop to terminate immediately.",
                 priority: 1)]
    public class Break : Hyphommand
    {
        public override void OnEnter()
        {
            base.OnEnter();
            ConditionHyphommand loop = FindEnclosingLoop();
            if (loop == null)
            {
                string logMessage = $"Break called but found no enclosing looping construct. " +
                $"{LocationIdentifier}";
                Debug.LogError(logMessage);
                Continue();
                return;
            }

            loop.MoveToEnd();
        }

        private ConditionHyphommand FindEnclosingLoop()
        {
            IReadOnlyList<ICommand> cmdList = ParentBlock.CommandList;
            for (int i = CommandIndex - 1; i >= 0; --i)
            {
                ICommand command = cmdList[i];
                if (command is ConditionHyphommand { IsLooping: true } candidate)
                {
                    return candidate;
                }
            }

            return null;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
