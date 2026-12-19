using UnityEngine.Serialization;
using UnityEngine;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// The block will execute when the desired OnTransform related
    /// message for the Monobehaviour is received.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Transform",
                      "The block will execute when the desired OnTransform " +
                      "related message for the Nonobehaviour is received.",
                      showInMenu: false)]
    [AddComponentMenu("")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.TransformChanged))]
    public class TransformChanged : EventHandler
    {

        [System.Flags]
        public enum TransformMessageFlags
        {
            OnTransformChildrenChanged = 1 << 0,
            OnTransformParentChanged = 1 << 1,
        }

        [Tooltip("Which of the OnTransformChanged messages to trigger on.")]
        [SerializeField]
        [EnumFlag]
[FormerlySerializedAs("FireOn")]
        protected TransformMessageFlags FireOn = TransformMessageFlags.OnTransformChildrenChanged | TransformMessageFlags.OnTransformParentChanged;

        private void OnTransformChildrenChanged()
        {
            if ((FireOn & TransformMessageFlags.OnTransformChildrenChanged) != 0)
            {
                ExecuteBlock();
            }
        }

        private void OnTransformParentChanged()
        {
            if ((FireOn & TransformMessageFlags.OnTransformParentChanged) != 0)
            {
                ExecuteBlock();
            }
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.TransformChanged)successor;
            next._fireOn = (AtMycelia.Hyphlow.TransformChanged.TransformMessageFlags)(int)FireOn;
        }
#endif
    }
}
