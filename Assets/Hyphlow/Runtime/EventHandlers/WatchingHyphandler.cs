using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Base for Hyphandlers that respond to Unity messages sent to some object, which they get
    /// through a notifier component (<typeparamref name="TNotifier"/>) added to the watched
    /// object.
    /// </summary>
    [Serializable]
    public abstract class WatchingHyphandler<TNotifier> : Hyphandler
        where TNotifier : Component
    {
        [Tooltip("The object to watch. If left empty, the Flowchart's GameObject is watched.")]
        [ContentTypeConstraint(typeof(GameObject), typeof(Transform), typeof(Component))]
        [SerializeField] protected internal AnyVariableData _toWatch = new AnyVariableData();

        public virtual AnyVariableData ToWatch => _toWatch;

        /// <summary>
        /// The watched object is looked up when subscribing, so call this after changing it (or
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

            // Unsubscribes from the remembered notifier, since the watched object may have changed
            if (_notifier != null)
            {
                Unsubscribe(_notifier);
                _notifier = null;
            }

            if (!on)
            {
                return;
            }

            GameObject watched = HolderOf(_toWatch.BoxedValue);
            if (watched == null)
            {
                watched = HostGameObject;
            }

            _notifier = watched.GetOrAddComponent<TNotifier>();
            Subscribe(_notifier);
        }

        [NonSerialized] private TNotifier _notifier;

        protected abstract void Subscribe(TNotifier notifier);

        protected abstract void Unsubscribe(TNotifier notifier);

        /// <summary>
        /// Summary text of the form "what: watched object", leaving the object out if it isn't
        /// set.
        /// </summary>
        protected string SummaryFor(string what)
        {
            string watchedName = NameOf(_toWatch);
            return watchedName == null ?
                what :
                $"{what}: {watchedName}";
        }
    }
}
