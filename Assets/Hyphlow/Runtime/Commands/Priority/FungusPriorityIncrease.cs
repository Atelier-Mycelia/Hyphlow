using System;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Increases the FungusPriority count, causing the related FungusPrioritySignals to fire. Intended to be used to notify external systems that fungus is doing something important and they should perhaps pause.
    /// </summary>
    [Serializable]
    [CommandInfo("PrioritySignals",
                 "Priority Up",
                 "Increases the FungusPriority count, causing the related FungusPrioritySignals to fire. Intended to be used to notify external systems that fungus is doing something important and they should perhaps pause.",
                 priority: 1)]
    public class FungusPriorityIncrease : Hyphommand
    {
        public override void OnEnter()
        {
            base.OnEnter();
            FungusPrioritySignals.DoIncreasePriorityDepth();

            Continue();
        }
    }
}
