using System;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Base for Hyphandlers that listen to UI controls on target objects. A target can be a
    /// GameObject, Transform or Component, given directly or through a variable.
    /// </summary>
    [Serializable]
    public abstract class UiHyphandler : Hyphandler
    {
        /// <summary>
        /// Controls are looked up when subscribing, so call this after changing a target (or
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
                // Mustn't depend on the targets, which may have been changed or destroyed
                StopListening();
                return;
            }

            if (!TryStartListening())
            {
                LogMissingControl();
            }
        }

        /// <summary>
        /// Subscribe to the controls on the targets. Return false if there are none.
        /// </summary>
        protected abstract bool TryStartListening();

        protected void LogMissingControl()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            string logMessage = $"{GetType().Name} event handler requires a target with " +
                $"{RequiredControlName}.";
            Debug.LogError(logMessage, ParentFlowchart);
        }

        /// <summary>
        /// For error messages, such as "a Slider".
        /// </summary>
        protected abstract string RequiredControlName { get; }

        /// <summary>
        /// Unsubscribe from whatever <see cref="TryStartListening"/> subscribed to, if anything.
        /// </summary>
        protected abstract void StopListening();

        /// <summary>
        /// The GameObject a target value refers to, or null if there isn't a living one.
        /// </summary>
        protected static GameObject HolderOf(object targetValue)
        {
            // The cast to UnityObj makes the null check catch destroyed objects too
            if (targetValue as UnityObj == null)
            {
                return null;
            }

            return targetValue is Component component ?
                component.gameObject :
                targetValue as GameObject;
        }

        /// <summary>
        /// What to call a target in summaries, or null if it isn't set.
        /// </summary>
        protected static string NameOf(AnyVariableData target)
        {
            IVariable variable = target?.VarRef;
            if (variable != null)
            {
                return variable.Key;
            }

            UnityObj value = target?.BoxedValue as UnityObj;
            return value != null ?
                value.name :
                null;
        }

        protected const string NoTargetSummary = "Error: no target set.";
    }
}
