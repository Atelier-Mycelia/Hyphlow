using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Get a property of a ControllerColliderHit, what a CharacterController reports when it
    /// bumps into something
    /// </summary>
    [Serializable]
    [CommandInfo("Property",
                 "ControllerColliderHit",
                 "Get or Set a property of a ControllerColliderHit component", priority: 1)]
    public class ControllerColliderHitProperty : InOutPropertyHyphommand
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum Property
        {
            Collider,
            Rigidbody,
            GameObject,
            Transform,
            Point,
            Normal,
            MoveDirection,
            MoveLength,
        }

        [SerializeField]
        protected internal Property _property;

        [SerializeField]
        protected internal ControllerColliderHitData _hitData = new ControllerColliderHitData();

        [Tooltip("Variable to put the current value into")]
        [SerializeField]
        [ContentTypeConstraint(typeof(Collider), typeof(Rigidbody), typeof(GameObject),
            typeof(Transform), typeof(Vector3), typeof(Vector4), typeof(float))]
        protected internal VariableReference _inOutRef = new VariableReference();

        protected override VariableReference InOutRef => _inOutRef;
        protected override VariableData TargetData => _hitData;
        protected override string TargetTypeName => nameof(ControllerColliderHit);
        protected override string PropertyName => _property.ToString();

        protected override Type PropertyType
        {
            get
            {
                switch (_property)
                {
                    case Property.Collider: return typeof(Collider);
                    case Property.Rigidbody: return typeof(Rigidbody);
                    case Property.GameObject: return typeof(GameObject);
                    case Property.Transform: return typeof(Transform);
                    case Property.MoveLength: return typeof(float);
                    default: return typeof(Vector3);
                }
            }
        }

        // A hit only reports what happened
        protected override bool IsReadOnly => true;

        protected override object ReadProperty()
        {
            ControllerColliderHit target = _hitData.Value;
            switch (_property)
            {
                case Property.Collider: return target.collider;
                case Property.Rigidbody: return target.rigidbody;
                case Property.GameObject: return target.gameObject;
                case Property.Transform: return target.transform;
                case Property.Point: return target.point;
                case Property.Normal: return target.normal;
                case Property.MoveDirection: return target.moveDirection;
                case Property.MoveLength: return target.moveLength;
                default: throw new System.ArgumentOutOfRangeException(nameof(_property));
            }
        }

        protected override void WriteProperty(object value)
        {
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Physics;
        }
    }
}
