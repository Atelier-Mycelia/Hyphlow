using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Sets a variable to a new value using a simple arithmetic operation.
    /// The value can be a constant or reference another variable of the same type.
    /// </summary>
    [Serializable]
    [CommandInfo("Variable",
                 "Set Variable",
                 "Sets a Muscariable (or legacy Flowchart variable) to a new value using a " +
                 "simple arithmetic operation. The value can be a constant or reference another " +
                 "variable of the same type.",
                 priority: 1)]
    public class SetVariable : Hyphommand
    {
        [Tooltip("The type of math operation to be performed")]
        [SerializeField, HideInInspector] protected internal SetOperator _setOperator;

        // Holds both the LHS variable reference and the RHS data. Its drawer also picks the
        // operator.
        [VariableOperation(nameof(_setOperator))]
        [SerializeField] protected internal AnyVariableAndDataPair _anyVar = new AnyVariableAndDataPair();

        public override bool NonStandardPaste => true;

        /// <summary>
        /// The type of math operation to be performed.
        /// </summary>
        public virtual SetOperator SetOperator => _setOperator;

        public override void OnEnter()
        {
            base.OnEnter();
            DoSetOperation();
            Continue();
        }

        protected virtual void DoSetOperation()
        {
            if (_anyVar.LhsVariable == null)
            {
                return;
            }

            _anyVar.SetOp(_setOperator);
        }

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _anyVar ??= new AnyVariableAndDataPair();
            _variableDataCache.Add(_anyVar.Data);
        }

        public override void Refresh()
        {
            base.Refresh();
            _anyVar?.Refresh();
        }

        public override string GetSummary()
        {
            IVariable lhsVar = _anyVar.LhsVariable;
            if (lhsVar == null)
            {
                return "Error: Variable not selected";
            }

            string setOperatorDesc = VariableUtil.GetSetOperatorDescription(_setOperator);
            string dataDesc = _anyVar.GetDataDescription();
            string description = $"{lhsVar.Key} {setOperatorDesc} {dataDesc}";

            // If the variable doesn't share an owner with us, make that clear
            bool varBelongsToSomethingElse = UnityNull.IsAlive(lhsVar.Owner) &&
                !ReferenceEquals(lhsVar.Owner, GetFlowchart());
            if (varBelongsToSomethingElse)
            {
                description = $"{lhsVar.Owner.Name}." + description;
            }

            return description;
        }

        public override bool HasReference(IVariable variable)
        {
            return _anyVar.HasReference(variable);
        }

        public override Color GetButtonColor()
        {
            return new Color32(253, 253, 150, 255);
        }
    }
}
