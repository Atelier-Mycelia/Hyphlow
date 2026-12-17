using System;
using System.Collections;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Waits for period of time before executing the next command in the block.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Wait",
                 "Waits for period of time before executing the next command in the block.",
                 priority: 1)]
    public class Wait : Hyphommand
    {
        [Tooltip("Duration to wait for")]
        [SerializeField] protected internal FloatData _duration = new FloatData(1);

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_duration);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            _waiting = StartCoroutine(WaitThenContinue());

            // No active Flowchart to run the wait on, so there's nothing to wait with
            if (_waiting == null)
            {
                Continue();
            }
        }

        [NonSerialized] private Coroutine _waiting;

        private IEnumerator WaitThenContinue()
        {
            yield return new WaitForSeconds(_duration.Value);
            OnWaitComplete();
        }

        protected virtual void OnWaitComplete()
        {
            _waiting = null;
            Continue();
        }

        public override void OnStopExecuting()
        {
            CancelWait();
        }

        protected void CancelWait()
        {
            StopCoroutine(_waiting);
            _waiting = null;
        }

        public override string GetSummary()
        {
            string result = $"{_duration.Value} second(s)";
            IVariable varRef = _duration.VarRef;
            if (varRef != null)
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
    }
}
