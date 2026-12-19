using UnityEngine.Serialization;
using UnityEngine;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// The block will execute every chosen Update, or FixedUpdate or LateUpdate.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Update",
                      "The block will execute every chosen Update, or FixedUpdate or LateUpdate.",
                      showInMenu: false)]
    [AddComponentMenu("")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.UpdateTick))]
    public class UpdateTick : EventHandler
    {
        [System.Flags]
        public enum UpdateMessageFlags
        {
            Update = 1 << 0,
            FixedUpdate = 1 << 1,
            LateUpdate = 1 << 2,
        }

        [Tooltip("Which of the Update messages to trigger on.")]
        [SerializeField]
        [EnumFlag]
        [FormerlySerializedAs("FireOn")]
        protected UpdateMessageFlags _fireOn = UpdateMessageFlags.Update;

        private void Update()
        {
            if (ShouldFireOn(UpdateMessageFlags.Update))
            {
                ExecuteBlock();
            }
        }

        private bool ShouldFireOn(UpdateMessageFlags flags)
        {
            bool result = (_fireOn & flags) != 0;
            return result;
        }

        private void FixedUpdate()
        {
            if (ShouldFireOn(UpdateMessageFlags.FixedUpdate))
            {
                ExecuteBlock();
            }
        }

        private void LateUpdate()
        {
            if (ShouldFireOn(UpdateMessageFlags.LateUpdate))
            {
                ExecuteBlock();
            }
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.UpdateTick)successor;
            // The values of the two enums match, here and in the other handlers
            next._fireOn = (AtMycelia.Hyphlow.UpdateTick.UpdateMessageFlags)(int)_fireOn;
        }
#endif
    }
}