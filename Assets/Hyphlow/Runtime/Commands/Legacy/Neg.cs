using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Negate a float
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Neg))]
    [CommandInfo("Math",
                 "Negate",
                 "Negate a float", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Neg : BaseUnaryMathCommand
    {
        public override void OnEnter()
        {
            _outValue.Value = -(_inValue.Value);

            Continue();
        }
    }
}
