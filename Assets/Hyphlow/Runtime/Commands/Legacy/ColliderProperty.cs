using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set a property of a Collider component
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.ColliderProperty))]
    [CommandInfo("Property",
                 "Collider",
                 "Get or Set a property of a Collider component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class ColliderProperty : BaseInOutProperty
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum Property
        {
            Enabled,
            AttachedRigidbody,
            IsTrigger,
            ContactOffset,
        }

        [SerializeField]
        [FormerlySerializedAs("property")]
        protected Property _property;

        [SerializeField]
        [FormerlySerializedAs("colliderData")]
        protected ColliderThreeDData _colliderData = new ColliderThreeDData();

        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(bool), typeof(float), typeof(Rigidbody))]
        protected VariableReference _inOutRef = new VariableReference();

        protected override VariableReference InOutRef => _inOutRef;
        protected override VariableData TargetData => _colliderData;
        protected override string TargetTypeName => nameof(Collider);
        protected override string PropertyName => _property.ToString();

        protected override Type PropertyType
        {
            get
            {
                switch (_property)
                {
                    case Property.AttachedRigidbody: return typeof(Rigidbody);
                    case Property.ContactOffset: return typeof(float);
                    default: return typeof(bool);
                }
            }
        }

        protected override bool IsReadOnly => _property == Property.AttachedRigidbody;

        protected override object ReadProperty()
        {
            Collider target = _colliderData.Value;
            switch (_property)
            {
                case Property.Enabled: return target.enabled;
                case Property.AttachedRigidbody: return target.attachedRigidbody;
                case Property.IsTrigger: return target.isTrigger;
                case Property.ContactOffset: return target.contactOffset;
                default: throw new System.ArgumentOutOfRangeException(nameof(_property));
            }
        }

        protected override void WriteProperty(object value)
        {
            Collider target = _colliderData.Value;
            switch (_property)
            {
                case Property.Enabled: target.enabled = (bool)value; break;
                case Property.IsTrigger: target.isTrigger = (bool)value; break;
                case Property.ContactOffset: target.contactOffset = (float)value; break;
            }
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Physics;
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.ColliderProperty)successor;
            next._property = (AtMycelia.Hyphlow.ColliderProperty.Property)(int)_property;
            next._colliderData = _colliderData;
            next._inOutRef = _inOutRef;
        }
#endif
    }
}
