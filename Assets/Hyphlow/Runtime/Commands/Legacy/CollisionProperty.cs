using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;
// The Collision event handler shares the name
using UnityCollision = UnityEngine.Collision;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get a property of a Collision, such as the one a Collision event handler puts into a
    /// variable
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.CollisionProperty))]
    [CommandInfo("Property",
                 "Collision",
                 "Get or Set a property of a Collision component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class CollisionProperty : BaseInOutProperty
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum Property
        {
            RelativeVelocity,
            Rigidbody,
            Collider,
            Transform,
            GameObject,
            Impulse,
        }

        [SerializeField]
        [FormerlySerializedAs("property")]
        protected Property _property;

        [SerializeField]
        protected CollisionData _collisionData = new CollisionData();

        [Tooltip("Variable to put the current value into")]
        [SerializeField]
        [ContentTypeConstraint(typeof(Vector3), typeof(Vector4), typeof(Rigidbody), typeof(Collider),
            typeof(Transform), typeof(GameObject))]
        protected VariableReference _inOutRef = new VariableReference();

        // Used to be the target, as a legacy Variable component
        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("collisionVar")]
        protected CollisionVariable _oldCollisionVar;

        protected override VariableReference InOutRef => _inOutRef;
        protected override VariableData TargetData => _collisionData;
        protected override string TargetTypeName => nameof(UnityEngine.Collision);
        protected override string PropertyName => _property.ToString();

        protected override Type PropertyType
        {
            get
            {
                switch (_property)
                {
                    case Property.Rigidbody: return typeof(Rigidbody);
                    case Property.Collider: return typeof(Collider);
                    case Property.Transform: return typeof(Transform);
                    case Property.GameObject: return typeof(GameObject);
                    default: return typeof(Vector3);
                }
            }
        }

        // A collision only reports what happened
        protected override bool IsReadOnly => true;

        protected override object ReadProperty()
        {
            UnityCollision target = _collisionData.Value;
            switch (_property)
            {
                case Property.RelativeVelocity: return target.relativeVelocity;
                case Property.Rigidbody: return target.rigidbody;
                case Property.Collider: return target.collider;
                case Property.Transform: return target.transform;
                case Property.GameObject: return target.gameObject;
                case Property.Impulse: return target.impulse;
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
            CarryOldTarget(ref _oldCollisionVar);
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.CollisionProperty)successor;
            next._property = (AtMycelia.Hyphlow.CollisionProperty.Property)(int)_property;
            next._collisionData = _collisionData;
            next._inOutRef = _inOutRef;
        }
#endif
    }
}
