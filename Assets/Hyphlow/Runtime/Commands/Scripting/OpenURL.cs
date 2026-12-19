using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Opens the specified URL in the browser.
    /// </summary>
    [Serializable]
    [CommandInfo("Scripting",
                 "Open URL",
                 "Opens the specified URL in the browser.",
                 priority: 1)]
    public class OpenURL : Hyphommand
    {
        [Tooltip("URL to open in the browser")]
        [SerializeField] protected internal StringData _url = new StringData("");

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_url);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            Application.OpenURL(_url.Value);
            Continue();
        }

        public override string GetSummary()
        {
            return _url.Value;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_url.VarRef, variable) || base.HasReference(variable);
        }
    }
}
