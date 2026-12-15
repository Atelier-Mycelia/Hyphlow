using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Marks the end of a conditional block.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "End",
                 "Marks the end of a conditional block.",
                 priority: 1)]
    public class End : Hyphommand
    {
        public override void OnEnter()
        {
            base.OnEnter();
            if (Loop)
            {
                Continue(LoopBackIndex);
                return;
            }

            Continue();
        }

        /// <summary>
        /// Set to true by looping constructs to allow for loops to occur.
        /// </summary>
        public virtual bool Loop { get; set; }

        /// <summary>
        /// Set to the index of the owning looping construct.
        /// </summary>
        public virtual int LoopBackIndex { get; set; }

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
