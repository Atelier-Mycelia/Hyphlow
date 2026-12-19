using System;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// If the test expression is true, execute the following command block.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "If",
                 "If the test expression is true, execute the following command block.",
                 priority: 1)]
    public class If : VariableConditionHyphommand
    {
    }
}
