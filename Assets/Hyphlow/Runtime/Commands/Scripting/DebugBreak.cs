using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Calls Debug.Break if enabled. Also useful for putting a Visual Studio breakpoint within.
    /// </summary>
    [Serializable]
    [CommandInfo("Scripting",
                 "Debug Break",
                 "Calls Debug.Break if enabled. Also useful for putting a visual studio breakbpoint within.",
                 priority: 1)]
    public class DebugBreak : Hyphommand
    {
        // Not just "_enabled": Hyphommand already has one for the Command itself
        [SerializeField] protected internal BooleanData _breakEnabled = new BooleanData(true);

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_breakEnabled);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_breakEnabled.Value)
            {
                Debug.Break();
            }

            Continue();
        }

        public override string GetSummary()
        {
            return _breakEnabled.Value ? "enabled" : "disabled";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, _breakEnabled.VarRef) || base.HasReference(variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
