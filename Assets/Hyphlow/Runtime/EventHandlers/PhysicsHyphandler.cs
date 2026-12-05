using System;
using AtMycelia.Events;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Base for Hyphandlers that respond to physics messages, which they get through a
    /// <see cref="PhysicsEventNotifier"/> on the watched object.
    /// </summary>
    [Serializable]
    public abstract class PhysicsHyphandler : Hyphandler
    {
        // Values match the legacy handlers', so their data can be carried over as is
        [Flags]
        public enum PhysicsMessageType
        {
            Enter = 1 << 0,
            Stay = 1 << 1,
            Exit = 1 << 2,
        }

        [Tooltip("Which of the physics messages do we trigger on.")]
        [SerializeField]
        [EnumFlag("Fire On")]
        protected PhysicsMessageType _fireOn = PhysicsMessageType.Enter;

        [SerializeField] protected VarDataTagFilter _tagFilter = new VarDataTagFilter();

        [Tooltip("The object to watch. If left empty, the Flowchart's GameObject is watched.")]
        [ContentTypeConstraint(typeof(GameObject), typeof(Transform), typeof(Component))]
        [SerializeField] protected AnyVariableData _toWatch = new AnyVariableData();

        public virtual PhysicsMessageType FireOn
        {
            get => _fireOn;
            set => _fireOn = value;
        }

        public virtual VarDataTagFilter TagFilter => _tagFilter;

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

            _notifier = watched.GetOrAddComponent<PhysicsEventNotifier>();
            Subscribe(_notifier);
        }

        [NonSerialized] private PhysicsEventNotifier _notifier;

        protected abstract void Subscribe(PhysicsEventNotifier notifier);

        protected abstract void Unsubscribe(PhysicsEventNotifier notifier);

        protected bool ShouldRespondTo(PhysicsMessageType message, string tagOnOther)
        {
            return (_fireOn & message) != 0 && CanRespond && _tagFilter.PassesFilter(tagOnOther);
        }

        /// <summary>
        /// Gives the output variable what was hit, if there is such a variable and it can
        /// hold that kind of thing (2D and 3D physics use different types).
        /// </summary>
        protected static void TryOutput(VariableReference output, object hit)
        {
            IVariable variable = output.Variable;
            if (variable != null && variable.ContentType.IsInstanceOfType(hit))
            {
                output.SetValue(hit);
            }
        }

        public override string GetSummary()
        {
            if (_fireOn == 0)
            {
                return "Error: no physics message chosen.";
            }

            string watchedName = NameOf(_toWatch);
            return watchedName == null ?
                _fireOn.ToString() :
                $"{_fireOn}: {watchedName}";
        }
    }
}
