using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Command to execute and store the result of a Exp
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Exp))]
    [CommandInfo("Math",
                 "Exp",
                 "Command to execute and store the result of a Exp", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Exp : BaseUnaryMathCommand
    {
        public override void OnEnter()
        {
            _outValue.Value = Mathf.Exp(_inValue.Value);

            Continue();
        }
    }
}
