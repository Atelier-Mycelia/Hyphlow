using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Opens the specified URL in the browser.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.OpenURL))]
    [CommandInfo("Scripting",
                 "Open URL",
                 "Opens the specified URL in the browser.")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class OpenURL : Command
    {
        [Tooltip("URL to open in the browser")]
        [SerializeField] [FormerlySerializedAs("url")]
protected StringData url = new StringData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(url);
        }

        #region Public members

        public override void OnEnter()
        {
            Application.OpenURL(url.Value);

            Continue();
        }

        public override string GetSummary()
        {
            return url.Value;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(url.VarRef, variable) || base.HasReference(variable);
        }

        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.OpenURL)successor;
            next._url = url;
        }
#endif
    }
}
