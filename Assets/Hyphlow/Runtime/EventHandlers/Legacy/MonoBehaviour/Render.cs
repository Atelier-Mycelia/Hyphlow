using UnityEngine.Serialization;
using UnityEngine;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// The block will execute when the desired Rendering related message for the monobehaviour is received.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Render",
                      "The block will execute when the desired Rendering related " +
                      "message for the Monobehaviour is received.",
                      showInMenu: false)]
    [AddComponentMenu("")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Render))]
    public class Render : EventHandler
    {

        [System.Flags]
        public enum RenderMessageFlags
        {
            OnPostRender = 1 << 0,
            OnPreCull = 1 << 1,
            OnPreRender = 1 << 2,
            //OnRenderImage = 1 << 3,
            OnRenderObject = 1 << 4,
            OnWillRenderObject = 1 << 5,
            OnBecameInvisible = 1 << 6,
            OnBecameVisible = 1 << 7,
        }

        [Tooltip("Which of the Rendering messages to trigger on.")]
        [SerializeField]
        [EnumFlag]
[FormerlySerializedAs("FireOn")]
        protected RenderMessageFlags FireOn = RenderMessageFlags.OnWillRenderObject;

        private void OnPostRender()
        {
            if((FireOn & RenderMessageFlags.OnPostRender) != 0)
            {
                ExecuteBlock();
            }
        }

        private void OnPreCull()
        {
            if ((FireOn & RenderMessageFlags.OnPreCull) != 0)
            {
                ExecuteBlock();
            }
        }

        private void OnPreRender()
        {
            if ((FireOn & RenderMessageFlags.OnPreRender) != 0)
            {
                ExecuteBlock();
            }
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            //TODO
        }

        private void OnRenderObject()
        {
            if ((FireOn & RenderMessageFlags.OnRenderObject) != 0)
            {
                ExecuteBlock();
            }
        }

        private void OnWillRenderObject()
        {
            if ((FireOn & RenderMessageFlags.OnWillRenderObject) != 0)
            {
                ExecuteBlock();
            }
        }

        private void OnBecameInvisible()
        {
            if ((FireOn & RenderMessageFlags.OnBecameInvisible) != 0)
            {
                ExecuteBlock();
            }
        }

        private void OnBecameVisible()
        {
            if ((FireOn & RenderMessageFlags.OnBecameVisible) != 0)
            {
                ExecuteBlock();
            }
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Render)successor;
            // The successor has no OnPreCull, OnPreRender or OnPostRender (Built-in pipeline
            // only), so those bits would only linger in the data
            RenderMessageFlags supported = RenderMessageFlags.OnRenderObject |
                RenderMessageFlags.OnWillRenderObject |
                RenderMessageFlags.OnBecameInvisible |
                RenderMessageFlags.OnBecameVisible;
            next._fireOn = (AtMycelia.Hyphlow.Render.RenderMessageFlags)(int)(FireOn & supported);
        }
#endif
    }
}
