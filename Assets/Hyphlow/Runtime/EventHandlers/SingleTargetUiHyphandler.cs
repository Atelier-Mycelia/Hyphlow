using System;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Base for Hyphandlers that listen to one UI control on one target object.
    /// </summary>
    [Serializable]
    public abstract class SingleTargetUiHyphandler : UiHyphandler
    {
        [Tooltip("The object with the UI control to listen to")]
        [ContentTypeConstraint(typeof(GameObject), typeof(Transform), typeof(Component))]
        [SerializeField] protected internal AnyVariableData _target = new AnyVariableData();

        public virtual AnyVariableData Target => _target;

        /// <summary>
        /// The target itself if it's a TControl, or else the TControl on its GameObject.
        /// </summary>
        protected TControl FindOnTarget<TControl>() where TControl : Component
        {
            object value = _target.BoxedValue;
            // The cast to UnityObj makes the null check catch destroyed objects too
            if (value is TControl control && value as UnityObj != null)
            {
                return control;
            }

            GameObject holder = HolderOf(value);
            return holder != null ?
                holder.GetComponent<TControl>() :
                null;
        }

        public override string GetSummary()
        {
            return NameOf(_target) ?? NoTargetSummary;
        }
    }
}
