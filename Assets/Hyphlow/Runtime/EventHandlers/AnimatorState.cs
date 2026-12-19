using System;
using AtMycelia.Events;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the desired OnAnimator* message is received by the watched
    /// object, which needs an Animator for Unity to send them. Hyphandler successor to
    /// <see cref="Legacy.AnimatorState"/>.
    /// </summary>
    /// <remarks>
    /// Unlike the legacy handler, it keeps the Animator's built-in root motion going (see
    /// <see cref="AnimatorEventNotifier"/>).
    /// </remarks>
    [EventHandlerInfo("MonoBehaviour",
                      "Animator",
                      "The block will execute when the desired OnAnimator* " +
                      "message for the watched object is received.")]
    [Serializable]
    public class AnimatorState : WatchingHyphandler<AnimatorEventNotifier>
    {
        // Values match the legacy handler's, so its data can be carried over as is
        [Flags]
        public enum AnimatorMessageFlags
        {
            OnAnimatorIK = 1 << 0,
            OnAnimatorMove = 1 << 1,
        }

        [Tooltip("Which of the OnAnimator messages to trigger on.")]
        [SerializeField]
        [EnumFlag("Fire On")]
        protected internal AnimatorMessageFlags _fireOn = AnimatorMessageFlags.OnAnimatorMove;

        [Tooltip("IK layer to trigger on. Negative is all.")]
        [SerializeField] protected internal int _ikLayer = 1;

        public virtual AnimatorMessageFlags FireOn
        {
            get => _fireOn;
            set => _fireOn = value;
        }

        public virtual int IkLayer
        {
            get => _ikLayer;
            set => _ikLayer = value;
        }

        protected override void Subscribe(AnimatorEventNotifier notifier)
        {
            notifier.AnimatorIK += OnAnimatorIK;
            notifier.AnimatorMove += OnAnimatorMove;
        }

        protected override void Unsubscribe(AnimatorEventNotifier notifier)
        {
            notifier.AnimatorIK -= OnAnimatorIK;
            notifier.AnimatorMove -= OnAnimatorMove;
        }

        private void OnAnimatorIK(int layer)
        {
            bool shouldRespond = (_fireOn & AnimatorMessageFlags.OnAnimatorIK) != 0 &&
                (_ikLayer == layer || _ikLayer < 0) && CanRespond;
            if (shouldRespond)
            {
                ExecuteBlock();
            }
        }

        private void OnAnimatorMove()
        {
            if ((_fireOn & AnimatorMessageFlags.OnAnimatorMove) != 0 && CanRespond)
            {
                ExecuteBlock();
            }
        }

        public override string GetSummary()
        {
            if (_fireOn == 0)
            {
                return "Error: no animator message chosen.";
            }

            bool usesLayer = (_fireOn & AnimatorMessageFlags.OnAnimatorIK) != 0;
            string what = usesLayer ?
                $"{_fireOn} (IK layer {_ikLayer})" :
                _fireOn.ToString();
            return SummaryFor(what);
        }
    }
}
