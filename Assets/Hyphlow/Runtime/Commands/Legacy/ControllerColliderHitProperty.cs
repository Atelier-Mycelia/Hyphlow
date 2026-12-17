using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get a property of a ControllerColliderHit, what a CharacterController reports when it
    /// bumps into something
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.ControllerColliderHitProperty))]
    [CommandInfo("Property",
                 "ControllerColliderHit",
                 "Get or Set a property of a ControllerColliderHit component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class ControllerColliderHitProperty : BaseInOutProperty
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
        [FormerlySerializedAs("property")]
        protected Property _property;

        [SerializeField]
        protected ControllerColliderHitData _hitData = new ControllerColliderHitData();

        [Tooltip("Variable to put the current value into")]
        [SerializeField]
        [ContentTypeConstraint(typeof(Collider), typeof(Rigidbody), typeof(GameObject),
            typeof(Transform), typeof(Vector3), typeof(Vector4), typeof(float))]
        protected VariableReference _inOutRef = new VariableReference();

        // Used to be the target, as a legacy Variable component
        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("controllerColliderHitVar")]
        protected ControllerColliderHitVariable _oldHitVar;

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

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            CarryOldTarget(ref _oldHitVar);
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.ControllerColliderHitProperty)successor;
            next._property = (AtMycelia.Hyphlow.ControllerColliderHitProperty.Property)(int)_property;
            next._hitData = _hitData;
            next._inOutRef = _inOutRef;
        }
#endif
    }
}
