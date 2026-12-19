using System;
using AtMycelia.Events;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the desired OnParticle message is received by the watched
    /// object (the one with the particle system, or the one the particles hit).
    /// Hyphandler successor to <see cref="Legacy.Particle"/>.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Particle",
                      "The block will execute when the desired OnParticle " +
                      "message for the watched object is received.")]
    [Serializable]
    public class Particle : WatchingHyphandler<PhysicsEventNotifier>
    {
        // Values match the legacy handler's, so its data can be carried over as is
        [Flags]
        public enum ParticleMessageFlags
        {
            OnParticleCollision = 1 << 0,
            OnParticleTrigger = 1 << 1,
        }

        [Tooltip("Which of the Particle messages to trigger on.")]
        [SerializeField]
        [EnumFlag("Fire On")]
        protected internal ParticleMessageFlags _fireOn = ParticleMessageFlags.OnParticleCollision;

        [Tooltip("Only fire a collision if the tag of what the particles hit matches. Empty " +
            "means any will fire.")]
        [SerializeField] protected internal VarDataTagFilter _tagFilter = new VarDataTagFilter();

        [Tooltip("Optional variable to store the GameObject that the particles collided with.")]
        [ContentTypeConstraint(typeof(GameObject))]
        [SerializeField] protected internal VariableReference _output = new VariableReference();

        public virtual ParticleMessageFlags FireOn
        {
            get => _fireOn;
            set => _fireOn = value;
        }

        public virtual VarDataTagFilter TagFilter => _tagFilter;

        public virtual VariableReference Output => _output;

        protected override void Subscribe(PhysicsEventNotifier notifier)
        {
            notifier.ParticleCollision += OnParticleCollision;
            notifier.ParticleTrigger += OnParticleTrigger;
        }

        protected override void Unsubscribe(PhysicsEventNotifier notifier)
        {
            notifier.ParticleCollision -= OnParticleCollision;
            notifier.ParticleTrigger -= OnParticleTrigger;
        }

        private void OnParticleCollision(GameObject other)
        {
            bool shouldRespond = other != null &&
                (_fireOn & ParticleMessageFlags.OnParticleCollision) != 0 &&
                CanRespond && _tagFilter.PassesFilter(other.tag);
            if (!shouldRespond)
            {
                return;
            }

            IVariable variable = _output.Variable;
            if (variable != null && variable.ContentType.IsInstanceOfType(other))
            {
                _output.SetValue(other);
            }

            ExecuteBlock();
        }

        private void OnParticleTrigger()
        {
            if ((_fireOn & ParticleMessageFlags.OnParticleTrigger) != 0 && CanRespond)
            {
                ExecuteBlock();
            }
        }

        public override string GetSummary()
        {
            return _fireOn == 0 ?
                "Error: no particle message chosen." :
                SummaryFor(_fireOn.ToString());
        }
    }
}
