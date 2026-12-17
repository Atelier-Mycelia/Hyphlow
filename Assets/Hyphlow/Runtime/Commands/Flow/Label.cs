using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Marks a position in the command list for execution to jump to.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Label",
                 "Marks a position in the command list for execution to jump to.",
                 priority: 1)]
    public class Label : Hyphommand, ILabel
    {
        [Tooltip("Display name for the label")]
        [SerializeField] protected internal StringData _key = new StringData("");

        public virtual string Key
        {
            get => _key.Value;
            set => _key.Value = value;
        }

        public override bool SkipExecution => true;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_key);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            Continue();
        }

        public override string GetSummary()
        {
            string result = _key.Value;
            if (_key.RepresentingVar)
            {
                result = $"{_key.VarRef.Key} ({_key.Value})";
            }
            return result;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Label;
        }
    }
}
