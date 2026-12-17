using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Command to execute and store the result of a Abs
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Abs))]
    [CommandInfo("Math",
                 "Abs",
                 "Command to execute and store the result of a Abs", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Abs : BaseUnaryMathCommand
    {
        public override void OnEnter()
        {
            _outValue.Value = Mathf.Abs(_inValue.Value);

            Continue();
        }
    }
}
