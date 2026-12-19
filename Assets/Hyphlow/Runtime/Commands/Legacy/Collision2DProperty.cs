using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get a property of a Collision2D, such as the one a Collision event handler puts into a
    /// variable
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Collision2DProperty))]
    [CommandInfo("Property",
                 "Collision2D",
                 "Get or Set a property of a Collision2D component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Collision2DProperty : BaseInOutProperty
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum Property
        {
            Rigidbody,
            OtherRigidbody,
            Transform,
            GameObject,
            RelativeVelocity,
            Enabled,
            Collider,
            OtherCollider,
            ContactCount,
        }

        [SerializeField]
        [FormerlySerializedAs("property")]
        protected Property _property;

        [SerializeField]
        protected Collision2DData _collision2DData = new Collision2DData();

        [Tooltip("Variable to put the current value into")]
        [SerializeField]
        [ContentTypeConstraint(typeof(Collider2D), typeof(Rigidbody2D), typeof(Transform),
            typeof(GameObject), typeof(Vector2), typeof(bool), typeof(int))]
        protected VariableReference _inOutRef = new VariableReference();

        // Used to be the target, as a legacy Variable component
        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("collision2DVar")]
        protected Collision2DVariable _oldCollision2DVar;

        protected override VariableReference InOutRef => _inOutRef;
        protected override VariableData TargetData => _collision2DData;
        protected override string TargetTypeName => nameof(Collision2D);
        protected override string PropertyName => _property.ToString();

        protected override Type PropertyType
        {
            get
            {
                switch (_property)
                {
                    case Property.Rigidbody:
                    case Property.OtherRigidbody:
                        return typeof(Rigidbody2D);
                    case Property.Collider:
                    case Property.OtherCollider:
                        return typeof(Collider2D);
                    case Property.Transform: return typeof(Transform);
                    case Property.GameObject: return typeof(GameObject);
                    case Property.RelativeVelocity: return typeof(Vector2);
                    case Property.Enabled: return typeof(bool);
                    default: return typeof(int);
                }
            }
        }

        // A collision only reports what happened
        protected override bool IsReadOnly => true;

        protected override object ReadProperty()
        {
            Collision2D target = _collision2DData.Value;
            switch (_property)
            {
                case Property.Rigidbody: return target.rigidbody;
                case Property.OtherRigidbody: return target.otherRigidbody;
                case Property.Transform: return target.transform;
                case Property.GameObject: return target.gameObject;
                case Property.RelativeVelocity: return target.relativeVelocity;
                case Property.Enabled: return target.enabled;
                case Property.Collider: return target.collider;
                case Property.OtherCollider: return target.otherCollider;
                case Property.ContactCount: return target.contactCount;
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
            CarryOldTarget(ref _oldCollision2DVar);
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Collision2DProperty)successor;
            next._property = (AtMycelia.Hyphlow.Collision2DProperty.Property)(int)_property;
            next._collision2DData = _collision2DData;
            next._inOutRef = _inOutRef;
        }
#endif
    }
}
