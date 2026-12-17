using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Copy the value of the Priority Count to a local IntegerVariable, intended primarily to assist with debugging use of Priority.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.FungusPriorityCount))]
    [CommandInfo("PrioritySignals",
                 "Get Priority Count",
                 "Copy the value of the Priority Count to a local IntegerVariable, intended primarily to assist with debugging use of Priority.")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class FungusPriorityCount : Command
    {
        [VariableProperty(typeof(IntegerVariable))]
        public IntegerVariable outVar;

        public override void OnEnter()
        {
            outVar.Value = FungusPrioritySignals.CurrentPriorityDepth;

            Continue();
        }

        public override string GetSummary()
        {
            if(outVar == null)
            {
                return "Error: No out var supplied";
            }
            return outVar.Key;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(outVar, variable);
        }

        [SerializeField, HideInInspector] protected VariableReference _outVarRef = new VariableReference();

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (_outVarRef.Variable == null && Variable.CanBeLinkedTo(outVar))
            {
                _outVarRef.Variable = outVar;
            }
        }


#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.FungusPriorityCount)successor;
            next._outVar = _outVarRef;
        }
#endif
    }
}
