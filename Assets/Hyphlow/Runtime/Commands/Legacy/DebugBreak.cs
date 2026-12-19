using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Writes a log message to the debug console.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.DebugBreak))]
    [CommandInfo("Scripting",
                 "Debug Break",
                 "Calls Debug.Break if enabled. Also useful for putting a visual studio breakbpoint within.")]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class DebugBreak : Command
    {
        [SerializeField] [FormerlySerializedAs("enabled")]
new protected BooleanData enabled = new BooleanData(true);

        public override void OnEnter()
        {
            if (enabled.Value)
                Debug.Break();

            Continue();
        }

        public override string GetSummary()
        {
            return enabled.Value ? "enabled" : "disabled";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, enabled.VarRef);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.DebugBreak)successor;
            next._breakEnabled = enabled;
        }
#endif
    }
}
