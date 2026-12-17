using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Command to execute and store the result of a Sign
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Sign))]
    [CommandInfo("Math",
                 "Sign",
                 "Command to execute and store the result of a Sign", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Sign : BaseUnaryMathCommand
    {
        public override void OnEnter()
        {
            _outValue.Value = Mathf.Sign(_inValue.Value);

            Continue();
        }
    }
}
