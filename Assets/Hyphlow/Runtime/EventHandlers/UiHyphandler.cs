using System;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Base for Hyphandlers that listen to a UI control on a target object. The target can be a
    /// GameObject, Transform or Component, given directly or through a variable.
    /// </summary>
    [Serializable]
    public abstract class UiHyphandler : Hyphandler
    {
        [Tooltip("The object with the UI control to listen to")]
        [ContentTypeConstraint(typeof(GameObject), typeof(Transform), typeof(Component))]
        [SerializeField] protected AnyVariableData _target = new AnyVariableData();

        public virtual AnyVariableData Target => _target;

        /// <summary>
        /// The control is looked up when subscribing, so call this after changing the target (or
        /// the value of the variable it uses) to move the subscription over right away.
        /// </summary>
        public virtual void RefreshSubscription()
        {
            if (IsEnabled)
            {
                Disable();
                Enable();
            }
        }

        protected override void SetSubs(bool on)
        {
            base.SetSubs(on);
            if (!on)
            {
                // Mustn't depend on the target, which may have been changed or destroyed
                StopListening();
                return;
            }

            if (!TryStartListening() && Application.isPlaying)
            {
                string logMessage = $"{GetType().Name} event handler requires a target with " +
                    $"{RequiredControlName}.";
                Debug.LogError(logMessage, ParentFlowchart);
            }
        }

        /// <summary>
        /// Subscribe to the control on the target. Return false if there's no such control.
        /// </summary>
        protected abstract bool TryStartListening();

        /// <summary>
        /// Unsubscribe from whatever <see cref="TryStartListening"/> subscribed to, if anything.
        /// </summary>
        protected abstract void StopListening();

        /// <summary>
        /// For error messages, such as "a Slider".
        /// </summary>
        protected abstract string RequiredControlName { get; }

        /// <summary>
        /// The target itself if it's a TControl, or else the TControl on its GameObject.
        /// </summary>
        protected TControl FindOnTarget<TControl>() where TControl : Component
        {
            object value = _target.BoxedValue;
            // The casts to UnityObj make the null checks catch destroyed objects too
            if (value as UnityObj == null)
            {
                return null;
            }

            if (value is TControl control)
            {
                return control;
            }

            GameObject holder = value is Component component ?
                component.gameObject :
                value as GameObject;

            return holder != null ?
                holder.GetComponent<TControl>() :
                null;
        }

        public override string GetSummary()
        {
            IVariable variable = _target.VarRef;
            if (variable != null)
            {
                return variable.Key;
            }

            UnityObj value = _target.BoxedValue as UnityObj;
            return value != null ?
                value.name :
                "Error: no target set.";
        }
    }
}
