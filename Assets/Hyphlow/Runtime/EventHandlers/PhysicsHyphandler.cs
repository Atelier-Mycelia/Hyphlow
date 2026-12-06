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
    public abstract class PhysicsHyphandler : WatchingHyphandler<PhysicsEventNotifier>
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

        public virtual PhysicsMessageType FireOn
        {
            get => _fireOn;
            set => _fireOn = value;
        }

        public virtual VarDataTagFilter TagFilter => _tagFilter;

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

            return SummaryFor(_fireOn.ToString());
        }
    }
}
