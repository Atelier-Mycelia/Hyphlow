using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Copy the value of the Priority Count to a local IntegerVariable, intended primarily to assist with debugging use of Priority.
    /// </summary>
    [Serializable]
    [CommandInfo("PrioritySignals",
                 "Get Priority Count",
                 "Copy the value of the Priority Count to a local IntegerVariable, intended primarily to assist with debugging use of Priority.",
                 priority: 1)]
    public class FungusPriorityCount : Hyphommand
    {
        [ContentTypeConstraint(typeof(int))]
        [SerializeField] protected internal VariableReference _outVar = new VariableReference();

        public override void OnEnter()
        {
            base.OnEnter();
            if (_outVar.Variable != null)
            {
                _outVar.SetValue(FungusPrioritySignals.CurrentPriorityDepth);
            }

            Continue();
        }

        public override string GetSummary()
        {
            return _outVar.Variable == null ? "Error: No out var supplied" : _outVar.Variable.Key;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_outVar.Variable, variable) || base.HasReference(variable);
        }
    }
}
