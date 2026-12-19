using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute every chosen Update, or FixedUpdate or LateUpdate.
    /// Hyphandler successor to <see cref="Legacy.UpdateTick"/>.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Update",
                      "The block will execute every chosen Update, or FixedUpdate or LateUpdate.")]
    [Serializable]
    public class UpdateTick : Hyphandler
    {
        // Values match the legacy handler's, so its data can be carried over as is
        [Flags]
        public enum UpdateMessageFlags
        {
            Update = 1 << 0,
            FixedUpdate = 1 << 1,
            LateUpdate = 1 << 2,
        }

        [Tooltip("Which of the Update messages to trigger on.")]
        [SerializeField]
        [EnumFlag("Fire On")]
        protected internal UpdateMessageFlags _fireOn = UpdateMessageFlags.Update;

        public virtual UpdateMessageFlags FireOn
        {
            get => _fireOn;
            set => _fireOn = value;
        }

        // Listens to all three regardless, so that changing FireOn takes effect right away
        protected override void SetSubs(bool on)
        {
            base.SetSubs(on);
            TickSignals.Updated -= OnUpdate;
            TickSignals.FixedUpdated -= OnFixedUpdate;
            TickSignals.LateUpdated -= OnLateUpdate;

            if (on)
            {
                TickSignals.Updated += OnUpdate;
                TickSignals.FixedUpdated += OnFixedUpdate;
                TickSignals.LateUpdated += OnLateUpdate;
            }
        }

        private void OnUpdate() => OnTick(UpdateMessageFlags.Update);

        protected virtual void OnTick(UpdateMessageFlags tick)
        {
            bool shouldRespond = (_fireOn & tick) != 0 && CanRespond;
            if (shouldRespond)
            {
                ExecuteBlock();
            }
        }

        private void OnFixedUpdate() => OnTick(UpdateMessageFlags.FixedUpdate);

        private void OnLateUpdate() => OnTick(UpdateMessageFlags.LateUpdate);

        public override string GetSummary()
        {
            return _fireOn == 0 ?
                "Error: no update message chosen." :
                _fireOn.ToString();
        }
    }
}
