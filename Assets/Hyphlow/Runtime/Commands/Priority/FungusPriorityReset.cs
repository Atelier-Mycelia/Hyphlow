using System;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Resets the FungusPriority count to zero. Useful if you are among logic that is hard to have matching increase and decreases.
    /// </summary>
    [Serializable]
    [CommandInfo("PrioritySignals",
                 "Priority Reset",
                 "Resets the FungusPriority count to zero. Useful if you are among logic that is hard to have matching increase and decreases.",
                 priority: 1)]
    public class FungusPriorityReset : Hyphommand
    {
        public override void OnEnter()
        {
            base.OnEnter();
            FungusPrioritySignals.DoResetPriority();

            Continue();
        }
    }
}
