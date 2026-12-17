using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Move execution to a specific Label command in the same block.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Jump",
                 "Move execution to a specific Label command in the same block",
                 priority: 1)]
    public class Jump : Hyphommand
    {
        [Tooltip("Name of a label in this block to jump to")]
        [SerializeField] protected internal StringData _targetLabel = new StringData("");

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_targetLabel);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_targetLabel.Value == "")
            {
                Continue();
                return;
            }

            ILabel label = FindTargetLabel();
            if (label != null)
            {
                Continue(label.CommandIndex + 1);
                return;
            }

            _logMessage = "Label not found: " + _targetLabel.Value;
            Debug.LogWarning(_logMessage);
            Continue();
        }

        private ILabel FindTargetLabel()
        {
            var commandList = ParentBlock.CommandList;
            for (int i = 0; i < commandList.Count; i++)
            {
                if (commandList[i] is ILabel label &&
                    label.Key == _targetLabel.Value)
                {
                    return label;
                }
            }

            return null;
        }

        public override string GetSummary()
        {
            if (_targetLabel.Value == "")
            {
                return "Error: No label selected";
            }

            string result = "To " + _targetLabel.Value;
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
    }
}
