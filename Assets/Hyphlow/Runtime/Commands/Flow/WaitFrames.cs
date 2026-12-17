using System;
using System.Collections;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Waits for a number of frames before executing the next command in the block.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Wait Frames",
                 "Waits for a number of frames before executing the next command in the block.",
                 priority: 1)]
    public class WaitFrames : Hyphommand
    {
        [Tooltip("Number of frames to wait for")]
        [SerializeField] protected internal IntegerData _frameCount = new IntegerData(1);

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_frameCount);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            _waiting = StartCoroutine(WaitForFrames());

            // No active Flowchart to run the wait on, so there's nothing to wait with
            if (_waiting == null)
            {
                Continue();
            }
        }

        [NonSerialized] private Coroutine _waiting;

        private IEnumerator WaitForFrames()
        {
            int count = _frameCount.Value;
            while (count > 0)
            {
                yield return new WaitForEndOfFrame();
                count--;
            }

            _waiting = null;
            Continue();
        }

        public override void OnStopExecuting()
        {
            StopCoroutine(_waiting);
            _waiting = null;
        }

        public override string GetSummary()
        {
            return _frameCount.Value + " frames";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_frameCount.VarRef, variable) || base.HasReference(variable);
        }
    }
}
