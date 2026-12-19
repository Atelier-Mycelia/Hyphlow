using System;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Continuously loop through a block of commands while the condition is true. Use the Break command to force the loop to terminate immediately.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "While",
                 "Continuously loop through a block of commands while the condition is true. Use the Break command to force the loop to terminate immediately.",
                 priority: 1)]
    public class While : If
    {
        public override bool IsLooping => true;
    }
}
