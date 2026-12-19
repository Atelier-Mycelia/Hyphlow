using System;
using AtMycelia.Events;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when a 2d or 3d physics trigger matching some basic conditions is
    /// met. Hyphandler successor to <see cref="Legacy.Trigger"/>.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Trigger",
                      "The block will execute when a 2d or 3d physics trigger matching some basic conditions is met.")]
    [Serializable]
    public class Trigger : PhysicsHyphandler
    {
        [Tooltip("Optional variable to store what caused the trigger to occur: its collider, or " +
            "a GameObject, Transform or Component variable gets the object that was hit.")]
        [ContentTypeConstraint(typeof(Collider), typeof(Collider2D), typeof(GameObject),
            typeof(Transform), typeof(Component))]
        [SerializeField] protected internal VariableReference _output = new VariableReference();

        public virtual VariableReference Output => _output;

        protected override void Subscribe(PhysicsEventNotifier notifier)
        {
            notifier.TriggerEnter += OnEnter;
            notifier.TriggerStay += OnStay;
            notifier.TriggerExit += OnExit;
            notifier.TriggerEnter2D += OnEnter2D;
            notifier.TriggerStay2D += OnStay2D;
            notifier.TriggerExit2D += OnExit2D;
        }

        protected override void Unsubscribe(PhysicsEventNotifier notifier)
        {
            notifier.TriggerEnter -= OnEnter;
            notifier.TriggerStay -= OnStay;
            notifier.TriggerExit -= OnExit;
            notifier.TriggerEnter2D -= OnEnter2D;
            notifier.TriggerStay2D -= OnStay2D;
            notifier.TriggerExit2D -= OnExit2D;
        }

        private void OnEnter(Collider other) => Respond(PhysicsMessageType.Enter, other);

        protected virtual void Respond(PhysicsMessageType message, Component other)
        {
            if (other != null && ShouldRespondTo(message, other.tag))
            {
                TryOutput(_output, other, other);
                ExecuteBlock();
            }
        }

        private void OnStay(Collider other) => Respond(PhysicsMessageType.Stay, other);

        private void OnExit(Collider other) => Respond(PhysicsMessageType.Exit, other);

        private void OnEnter2D(Collider2D other) => Respond(PhysicsMessageType.Enter, other);

        private void OnStay2D(Collider2D other) => Respond(PhysicsMessageType.Stay, other);

        private void OnExit2D(Collider2D other) => Respond(PhysicsMessageType.Exit, other);
    }
}
