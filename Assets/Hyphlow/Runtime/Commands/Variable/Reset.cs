using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Resets the state of all commands and variables in the Flowchart.
    /// </summary>
    [Serializable]
    [CommandInfo("Variable",
                 "Reset",
                 "Resets the state of all commands and variables in the Flowchart.",
                 priority: 1)]
    public class Reset : Hyphommand
    {
        [Tooltip("Reset state of all commands in the script")]
        [SerializeField] protected internal bool _resetCommands = true;

        [Tooltip("Reset variables back to their default values")]
        [SerializeField] protected internal bool _resetVariables = true;

        public override void OnEnter()
        {
            base.OnEnter();
            GetFlowchart().ResetFlowchart(_resetCommands, _resetVariables);
            Continue();
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
