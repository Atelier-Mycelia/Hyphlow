using UnityEngine;
using UnityEngine.Serialization;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Move execution to a specific Label command in the same block.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Jump))]
    [CommandInfo("Flow", 
                 "Jump", 
                 "Move execution to a specific Label command in the same block", VisibleToUser = false)]
    [AddComponentMenu("")]
    [ExecuteInEditMode]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Jump : Command
    {
        [Tooltip("Name of a label in this block to jump to")]
        [SerializeField] protected StringData _targetLabel = new StringData("");

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_targetLabel);
        }

        #region Public members

        public override void OnEnter()
        {
            if (_targetLabel.Value == "")
            {
                Continue();
                return;
            }

            var commandList = ParentBlock.CommandList;
            for (int i = 0; i < commandList.Count; i++)
            {
                var command = commandList[i];
                ILabel label = command as ILabel;
                if (label != null && label.Key == _targetLabel.Value)
                {
                    Continue(label.CommandIndex + 1);
                    return;
                }
            }

            // Label not found
            Debug.LogWarning("Label not found: " + _targetLabel.Value);
            Continue();
        }

        public override string GetSummary()
        {
            string result = "To " + _targetLabel.Value;
            if (_targetLabel.Value == "")
            {
                return "Error: No label selected";
            }

            if (_targetLabel.RepresentingVar)
            {
                result += $" ({_targetLabel.VarRef.Key})";
            }

            return result;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.ConditionalLogic;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_targetLabel.VarRef, variable) ||
                base.HasReference(variable);
        }

        #endregion

        #region Backwards compatibility

        [HideInInspector] [FormerlySerializedAs("targetLabel")] public Legacy.Label targetLabelOLD;

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (targetLabelOLD != null)
            {
                _targetLabel.Value = targetLabelOLD.Key;
                targetLabelOLD = null;
            }
        }

        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Jump)successor;
            next._targetLabel = _targetLabel;
        }
#endif
    }
}
