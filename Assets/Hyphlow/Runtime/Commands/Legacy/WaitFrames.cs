using UnityEngine.Serialization;
using UnityEngine;
using System.Collections;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Waits for a number of frames before executing the next command in the block.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.WaitFrames))]
    [CommandInfo("Flow", 
                 "Wait Frames", 
                 "Waits for a number of frames before executing the next command in the block.", VisibleToUser = false)]
    [AddComponentMenu("")]
    [ExecuteInEditMode]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class WaitFrames : Command
    {
        [Tooltip("Number of frames to wait for")]
        [SerializeField] [FormerlySerializedAs("frameCount")]
protected IntegerData frameCount = new IntegerData(1);

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(frameCount);
        }

        protected virtual IEnumerator WaitForFrames()
        {
            int count = frameCount.Value;
            while (count > 0)
            {
                yield return new WaitForEndOfFrame();
                count--;
            }

            Continue();
        }

        #region Public members

        public override void OnEnter()
        {
            StartCoroutine(WaitForFrames());
        }

        public override string GetSummary()
        {
            return frameCount.Value.ToString() + " frames";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(frameCount.integerRef, variable) || base.HasReference(variable);
        }

        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.WaitFrames)successor;
            next._frameCount = frameCount;
        }
#endif
    }
}
