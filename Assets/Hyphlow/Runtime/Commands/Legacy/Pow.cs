using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Raise a value to the power of another
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Pow))]
    [CommandInfo("Math",
                 "Pow",
                 "Raise a value to the power of another.", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Pow : Command
    {
        [SerializeField]
[FormerlySerializedAs("baseValue")]
[FormerlySerializedAs("exponentValue")]
        protected FloatData baseValue, exponentValue;

        [Tooltip("Where the result of the function is stored.")]
        [SerializeField]
[FormerlySerializedAs("outValue")]
        protected FloatData outValue;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(baseValue);
            _variableDataCache.Add(exponentValue);
            _variableDataCache.Add(outValue);
        }

        public override void OnEnter()
        {
            outValue.Value = Mathf.Pow(baseValue.Value, exponentValue.Value);

            Continue();
        }

        public override string GetSummary()
        {
            if (outValue.floatRef == null)
                return "Error: No out value selected";

            return outValue.floatRef.Key + " = " + baseValue.Value.ToString() + "^" + exponentValue.Value.ToString();
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(baseValue.VarRef, variable) || 
                ReferenceEquals(exponentValue.VarRef, variable) ||
                   ReferenceEquals(outValue.VarRef, variable);
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Pow)successor;
            next._baseValue = baseValue;
            next._exponentValue = exponentValue;
            next._outValue = outValue;
        }
#endif
    }
}
