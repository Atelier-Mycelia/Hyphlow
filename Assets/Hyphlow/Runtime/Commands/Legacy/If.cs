using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// If the test expression is true, execute the following command block.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.If))]
    [CommandInfo("Flow", 
                 "If", 
                 "If the test expression is true, execute the following command block.", VisibleToUser = false)]
    [AddComponentMenu("")]
    [MovedFrom("AtMycelia.Mycorrhiza.Commands")]
    public class If : VariableCondition
    {
    }
}