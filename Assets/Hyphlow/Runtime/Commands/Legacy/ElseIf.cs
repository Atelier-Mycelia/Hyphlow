using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Marks the start of a command block to be executed when the preceding If statement is False and the test expression is true.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.ElseIf))]
    [CommandInfo("Flow", 
                 "Else If", 
                 "Marks the start of a command block to be executed when the preceding If statement is False and the test expression is true.", VisibleToUser = false)]
    [AddComponentMenu("")]
    [MovedFrom("AtMycelia.Mycorrhiza.EventHandlers")]
    public class ElseIf : VariableCondition
    {
        protected override bool IsElseIf { get { return true; } }

        #region Public members

        public override bool CloseBlock()
        {
            return true;
        }

        #endregion
    }
}