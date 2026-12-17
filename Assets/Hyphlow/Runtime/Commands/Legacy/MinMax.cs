using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Command to store the min or max of 2 values
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.MinMax))]
    [CommandInfo("Math",
                 "MinMax",
                 "Command to store the min or max of 2 values", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class MinMax : Command
    {
        public enum Function
        {
           Min,
           Max
        }

        [Tooltip("Min Or Max")]
        [SerializeField]
[FormerlySerializedAs("function")]
        protected Function function = Function.Min;

        //[Tooltip("LHS Value ")]
        [SerializeField]
[FormerlySerializedAs("inLHSValue")]
[FormerlySerializedAs("inRHSValue")]
        protected FloatData inLHSValue, inRHSValue;

        //[Tooltip("Where the result of the function is stored.")]
        [SerializeField]
[FormerlySerializedAs("outValue")]
        protected FloatData outValue;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(inLHSValue);
            _variableDataCache.Add(inRHSValue);
            _variableDataCache.Add(outValue);
        }

        public override void OnEnter()
        {
            switch (function)
            {
                case Function.Min:
                    outValue.Value = Mathf.Min(inLHSValue.Value, inRHSValue.Value);
                    break;
                case Function.Max:
                    outValue.Value = Mathf.Max(inLHSValue.Value, inRHSValue.Value);
                    break;
                default:
                    break;
            }

            Continue();
        }

        public override string GetSummary()
        {
            return function.ToString() + " " +
                "out: " + (outValue.floatRef != null ? outValue.floatRef.Key : outValue.Value.ToString()) +
                " [" + inLHSValue.Value.ToString() + " - " + inRHSValue.Value.ToString() + "]";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(inLHSValue.VarRef, variable) || 
                ReferenceEquals(inRHSValue.VarRef, variable) || 
                ReferenceEquals(outValue.VarRef, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.MinMax)successor;
            next._inLhsValue = inLHSValue;
            next._inRhsValue = inRHSValue;
            next._outValue = outValue;
            next._function = (AtMycelia.Hyphlow.MinMax.Function)(int)function;
        }
#endif
    }
}
