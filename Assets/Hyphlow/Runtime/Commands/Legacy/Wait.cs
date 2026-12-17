using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Waits for period of time before executing the next command in the block.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Wait))]
    [CommandInfo("Flow", 
                 "Wait", 
                 "Waits for period of time before executing the next command in the block.", VisibleToUser = false)]
    [AddComponentMenu("")]
    [ExecuteInEditMode]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Wait : Command
    {
        [Tooltip("Duration to wait for")]
        [SerializeField] protected FloatData _duration = new FloatData(1);

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_duration);
        }

        protected virtual void OnWaitComplete()
        {
            Continue();
        }

        #region Public members

        public override void OnEnter()
        {
            Invoke (nameof(OnWaitComplete), _duration.Value);
        }

        public override string GetSummary()
        {
            string result = $"{_duration.Value} second(s)";
            IVariable varRef = _duration.VarRef;
            bool durationIsVar = varRef != null;
            
            if (durationIsVar)
            {
                result = $"{varRef.Key} ({_duration.Value}) second(s)";
            }

            return result;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_duration.VarRef, variable) || base.HasReference(variable);
        }

        #endregion

        #region Backwards compatibility

        [HideInInspector] [FormerlySerializedAs("duration")] public float durationOLD;

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (durationOLD != default(float))
            {
                _duration.Value = durationOLD;
                durationOLD = default(float);
            }
        }

        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Wait)successor;
            next._duration = _duration;
        }
#endif
    }
}
