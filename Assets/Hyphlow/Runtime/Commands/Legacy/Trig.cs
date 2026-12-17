using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Command to execute and store the result of basic trigonometry
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Trig))]
    [CommandInfo("Math",
                 "Trig",
                 "Command to execute and store the result of basic trigonometry", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Trig : BaseUnaryMathCommand
    {
        public enum Function
        {
            Rad2Deg,
            Deg2Rad,
            ACos,
            ASin,
            ATan,
            Cos,
            Sin,
            Tan
        }
        
        [Tooltip("Trigonometric function to run.")]
        [SerializeField]
[FormerlySerializedAs("function")]
        protected Function function = Function.Sin;
        
        public override void OnEnter()
        {
            switch (function)
            {
                case Function.Rad2Deg:
                    _outValue.Value = _inValue.Value * Mathf.Rad2Deg;
                    break;
                case Function.Deg2Rad:
                    _outValue.Value = _inValue.Value * Mathf.Deg2Rad;
                    break;
                case Function.ACos:
                    _outValue.Value = Mathf.Acos(_inValue.Value);
                    break;
                case Function.ASin:
                    _outValue.Value = Mathf.Asin(_inValue.Value);
                    break;
                case Function.ATan:
                    _outValue.Value = Mathf.Atan(_inValue.Value);
                    break;
                case Function.Cos:
                    _outValue.Value = Mathf.Cos(_inValue.Value);
                    break;
                case Function.Sin:
                    _outValue.Value = Mathf.Sin(_inValue.Value);
                    break;
                case Function.Tan:
                    _outValue.Value = Mathf.Tan(_inValue.Value);
                    break;
                default:
                    break;
            }
            
            Continue();
        }

        public override string GetSummary()
        {
            return function.ToString() + " " + base.GetSummary();
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Trig)successor;
            next._function = (AtMycelia.Hyphlow.Trig.Function)(int)function;
        }
#endif
    }
}
