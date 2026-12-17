using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Command to execute and store the result of a Log
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Log))]
    [CommandInfo("Math",
                 "Log",
                 "Command to execute and store the result of a Log", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Log : BaseUnaryMathCommand
    {
        public enum Mode
        {
            Base10,
            Natural
        }

        [Tooltip("Which log to use, natural or base 10")]
        [SerializeField]
[FormerlySerializedAs("mode")]
        protected Mode mode = Mode.Natural;

        public override void OnEnter()
        {
            switch (mode)
            {
                case Mode.Base10:
                    _outValue.Value = Mathf.Log10(_inValue.Value);
                    break;
                case Mode.Natural:
                    _outValue.Value = Mathf.Log(_inValue.Value);
                    break;
                default:
                    break;
            }

            Continue();
        }

        public override string GetSummary()
        {
            return mode.ToString() + " " + base.GetSummary();
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Log)successor;
            next._mode = (AtMycelia.Hyphlow.Log.Mode)(int)mode;
        }
#endif
    }
}
