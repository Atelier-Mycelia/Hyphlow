using System;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Marks the start of a command block to be executed when the preceding If statement is False and the test expression is true.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Else If",
                 "Marks the start of a command block to be executed when the preceding If statement is False and the test expression is true.",
                 priority: 1)]
    public class ElseIf : VariableConditionHyphommand
    {
        public override bool IsElseIf => true;

        public override bool CloseBlock()
        {
            return true;
        }
    }
}
