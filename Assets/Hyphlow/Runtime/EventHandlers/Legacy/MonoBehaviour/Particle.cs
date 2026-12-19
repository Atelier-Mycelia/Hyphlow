using UnityEngine.Serialization;
using UnityEngine;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// The block will execute when the desired OnParticle message for the monobehaviour is received.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Particle",
                      "The block will execute when the desired OnParticle " +
                      "message for the Monobehaviour is received.",
                      showInMenu: false)]
    [AddComponentMenu("")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Particle))]
    public class Particle : TagFilteredEventHandler
    {

        [System.Flags]
        public enum ParticleMessageFlags
        {
            OnParticleCollision = 1 << 0,
            OnParticleTrigger = 1 << 1,
           
        }

        [Tooltip("Which of the Rendering messages to trigger on.")]
        [SerializeField]
        [EnumFlag]
[FormerlySerializedAs("FireOn")]
        protected ParticleMessageFlags FireOn = ParticleMessageFlags.OnParticleCollision;

        [Tooltip("Optional variable to store the gameobject that particle collided with.")]
        [VariableProperty(typeof(GameObjectVariable))]
        [SerializeField] [FormerlySerializedAs("GOcolliderVar")]
protected GameObjectVariable GOcolliderVar;

        private void OnParticleCollision(GameObject other)
        {
            if ((FireOn & ParticleMessageFlags.OnParticleCollision) != 0)
            {
                if (DoesPassFilter(other.tag))
                {
                    if (GOcolliderVar != null)
                    {
                        GOcolliderVar.Value = other;
                    }

                    ExecuteBlock();
                }
            }
        }

        private void OnParticleTrigger()
        {
            if ((FireOn & ParticleMessageFlags.OnParticleTrigger) != 0)
            {
                ExecuteBlock();
            }
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Particle)successor;
            next._fireOn = (AtMycelia.Hyphlow.Particle.ParticleMessageFlags)(int)FireOn;
            // Read from the saved strings, as the runtime copy of them is never serialized
            if (tagFilter != null && tagFilter.Length > 0)
            {
                next._tagFilter = new VarDataTagFilter(tagFilter);
            }
            LinkLegacyVariable(next._output, GOcolliderVar);
        }
#endif
    }
}
