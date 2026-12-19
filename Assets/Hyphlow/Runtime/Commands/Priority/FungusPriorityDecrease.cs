using System;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Decrease the FungusPriority count, causing the related FungusPrioritySignals to fire. Intended to be used to notify external systems that fungus is doing something important and they should perhaps resume.
    /// </summary>
    [Serializable]
    [CommandInfo("PrioritySignals",
                 "Priority Down",
                 "Decrease the FungusPriority count, causing the related FungusPrioritySignals to fire. Intended to be used to notify external systems that fungus is doing something important and they should perhaps resume.",
                 priority: 1)]
    public class FungusPriorityDecrease : Hyphommand
    {
        public override void OnEnter()
        {
            base.OnEnter();
            FungusPrioritySignals.DoDecreasePriorityDepth();

            Continue();
        }
    }
}
