using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Stop executing the Block that contains this command.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Stop",
                 "Stop executing the Block that contains this command.",
                 priority: 1)]
    public class Stop : Hyphommand
    {
        public override void OnEnter()
        {
            base.OnEnter();
            OnExit();
            ParentBlock.Stop();
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
