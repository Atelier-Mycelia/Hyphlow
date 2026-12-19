using System;
using AtMycelia.Events;
using UnityEngine;
using UnityCollision = UnityEngine.Collision;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when a 2d or 3d physics collision matching some basic conditions
    /// is met. Hyphandler successor to <see cref="Legacy.Collision"/>.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Collision",
                      "The block will execute when a 2d or 3d physics collision matching some basic conditions is met.")]
    [Serializable]
    public class Collision : PhysicsHyphandler
    {
        [Tooltip("Optional variable to store the collision that caused the Block to execute. " +
            "A Collider, GameObject, Transform or Component variable gets what was hit " +
            "instead (without the contact data).")]
        [ContentTypeConstraint(typeof(UnityCollision), typeof(Collision2D), typeof(Collider),
            typeof(Collider2D), typeof(GameObject), typeof(Transform), typeof(Component))]
        [SerializeField] protected internal VariableReference _output = new VariableReference();

        public virtual VariableReference Output => _output;

        protected override void Subscribe(PhysicsEventNotifier notifier)
        {
            notifier.CollisionEnter += OnEnter;
            notifier.CollisionStay += OnStay;
            notifier.CollisionExit += OnExit;
            notifier.CollisionEnter2D += OnEnter2D;
            notifier.CollisionStay2D += OnStay2D;
            notifier.CollisionExit2D += OnExit2D;
        }

        protected override void Unsubscribe(PhysicsEventNotifier notifier)
        {
            notifier.CollisionEnter -= OnEnter;
            notifier.CollisionStay -= OnStay;
            notifier.CollisionExit -= OnExit;
            notifier.CollisionEnter2D -= OnEnter2D;
            notifier.CollisionStay2D -= OnStay2D;
            notifier.CollisionExit2D -= OnExit2D;
        }

        private void OnEnter(UnityCollision hit) => Respond(PhysicsMessageType.Enter, hit.collider, hit);

        protected virtual void Respond(PhysicsMessageType message, Component other, object collision)
        {
            if (other != null && ShouldRespondTo(message, other.tag))
            {
                TryOutput(_output, collision, other);
                ExecuteBlock();
            }
        }

        private void OnStay(UnityCollision hit) => Respond(PhysicsMessageType.Stay, hit.collider, hit);

        private void OnExit(UnityCollision hit) => Respond(PhysicsMessageType.Exit, hit.collider, hit);

        private void OnEnter2D(Collision2D hit) => Respond(PhysicsMessageType.Enter, hit.collider, hit);

        private void OnStay2D(Collision2D hit) => Respond(PhysicsMessageType.Stay, hit.collider, hit);

        private void OnExit2D(Collision2D hit) => Respond(PhysicsMessageType.Exit, hit.collider, hit);
    }
}
