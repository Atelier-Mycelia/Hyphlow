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
        protected internal PhysicsMessageType _fireOn = PhysicsMessageType.Enter;

        [SerializeField] protected internal VarDataTagFilter _tagFilter = new VarDataTagFilter();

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
        /// Gives the output variable what was hit, if there is such a variable. The physics
        /// message's own payload (<paramref name="hit"/>, such as a Collider or a Collision) goes
        /// in if the variable can hold it. Otherwise the variable gets whichever of the collider
        /// on the other object (<paramref name="other"/>), that object or its Transform fits,
        /// and a variable of some other component type gets that component from the object.
        /// A warning is logged, once, if there's nothing to give it (2D physics use different
        /// types than 3D, so a variable of the wrong dimension ends up there).
        /// </summary>
        protected void TryOutput(VariableReference output, object hit, Component other)
        {
            IVariable variable = output.Variable;
            if (variable == null)
            {
                return;
            }

            Type held = variable.ContentType;
            object[] candidates = { hit, other, other.gameObject, other.transform };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (held.IsInstanceOfType(candidates[i]))
                {
                    output.SetValue(candidates[i]);
                    return;
                }
            }

            Component component = typeof(Component).IsAssignableFrom(held) ?
                other.GetComponent(held) :
                null;
            if (component != null)
            {
                output.SetValue(component);
            }
            else
            {
                string logMessage = $"'{other.name}' has nothing that the output variable '{variable.Key}' " +
                    $"({held.Name}) can hold.";
                WarnOnce(logMessage);
            }
        }

        [NonSerialized] private bool _warnedAboutOutput;

        private void WarnOnce(string problem)
        {
            if (_warnedAboutOutput)
            {
                return;
            }

            _warnedAboutOutput = true;
            string blockName = UnityNull.IsAlive(ParentBlock) ?
                ParentBlock.BlockName :
                null;
            string logMessage = $"{GetType().Name} on Block '{blockName}': {problem}";
            Debug.LogWarning(logMessage, ParentFlowchart);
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
