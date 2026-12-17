using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Sets a variable to a new value using a simple arithmetic operation. 
    /// The value can be a constant or reference another variable of the same type.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.SetVariable))]
    [CommandInfo("Variable",
                 "Set Variable",
                 "Sets a Muscariable (or legacy Flowchart variable) to a new value using a " +
                "simple arithmetic operation. The value can be a constant or reference another " +
                "variable of the same type.", VisibleToUser = false)]
    [AddComponentMenu("")]
    [ExecuteInEditMode]
    [MovedFrom("AtMycelia.Mycorrhiza.Commands")]
    public class SetVariable : Command
    {
        [Tooltip("The type of math operation to be performed")]
        [FormerlySerializedAs("setOperator")]
        [SerializeField] protected SetOperator _setOperator;
        [FormerlySerializedAs("anyVar")]
        [SerializeField] protected AnyVariableAndDataPair _anyVar = new AnyVariableAndDataPair();
        // ^Contains both the LHS variable reference and the RHS data

#if UNITY_EDITOR
        public override bool NonStandardPaste => true;
#endif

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
            _variableDataCache.Add(_anyVar.Data);
        }

        #region Public members

        /// <summary>
        /// The type of math operation to be performed.
        /// </summary>
        public virtual SetOperator SetOperator { get { return _setOperator; } }

        public override void OnEnter()
        {
            DoSetOperation();

            Continue();
        }

        public override string GetSummary()
        {
            var lhsVar = _anyVar.LhsVariable;
            if (lhsVar == null)
            {
                return "Error: Variable not selected";
            }

            string setOperatorDesc = VariableUtil.GetSetOperatorDescription(_setOperator);
            string dataDesc = _anyVar.GetDataDescription();
            string description = $"{lhsVar.Key} {setOperatorDesc} {dataDesc}";
            // If the variable doesn't share an owner with us, we should make that clear
            // in the summary.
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

        #endregion

        #region Editor caches
#if UNITY_EDITOR
        protected override void RefreshVariableCache()
        {
            base.RefreshVariableCache();

            _anyVar ??= new AnyVariableAndDataPair();
            _anyVar.RefreshVariableCacheHelper(GetFlowchart(), ref _referencedVariables);
        }
#endif
        #endregion Editor caches

        #region backwards compat

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (Variable.CanBeLinkedTo(_oldVariable))
            {
                _anyVar.LhsVariable = _oldVariable;
                _oldVariable = null;
            }

            // This can run before the pair's own queued move, which it depends on
            _oldAnyVar?.Refresh();
            if (_oldAnyVar != null && _oldAnyVar.LhsVariable != null)
            {
                _anyVar.LhsVariable = _oldAnyVar.LhsVariable;
                _oldAnyVar = null;
            }

            _anyVar.Refresh();
        }

        [Tooltip("Variable to use in expression")]
        [VariableProperty]
        [FormerlySerializedAs("variable")]
        [SerializeField] protected Variable _oldVariable;

        [FormerlySerializedAs("anyVar")]
        [HideInInspector]
        [SerializeField] protected AnyVariableAndDataPair _oldAnyVar;

        protected override void OnEnable()
        {
            base.OnEnable();
            // We only want this check in the editor, not at runtime
            if (_oldVariable == null || Application.isPlaying)
            {
                return;
            }
            else
            {
                UpgradeLegacyData();
            }
        }
        #endregion
    

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.SetVariable)successor;
            next._setOperator = _setOperator;
            next._anyVar = _anyVar;
        }
#endif
    }
}
