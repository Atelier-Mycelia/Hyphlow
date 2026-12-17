using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Pass a value through an AnimationCurve
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Curve))]
    [CommandInfo("Math",
                 "Curve",
                 "Pass a value through an AnimationCurve", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Curve : BaseUnaryMathCommand
    {
        [SerializeField]
[FormerlySerializedAs("curve")]
        protected AnimationCurve curve = AnimationCurve.Linear(0, 0, 1, 1);

        public override void OnEnter()
        {
            _outValue.Value = curve.Evaluate(_inValue.Value);

            Continue();
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Curve)successor;
            next._curve = curve;
        }
#endif
    }
}
