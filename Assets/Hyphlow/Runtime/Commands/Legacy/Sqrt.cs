using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Command to execute and store the result of a Sqrt
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Sqrt))]
    [CommandInfo("Math",
                 "Sqrt",
                 "Command to execute and store the result of a Sqrt", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Sqrt : BaseUnaryMathCommand
    {
        public override void OnEnter()
        {
            _outValue.Value = Mathf.Sqrt(_inValue.Value);

            Continue();
        }
    }
}
