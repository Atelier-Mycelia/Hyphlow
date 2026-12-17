using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set a property of a Rigidbody2D component.
    /// Enum-typed properties (constraints, interpolation, etc.) are exchanged as ints.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Rigidbody2DProperty))]
    [CommandInfo("Property",
                 "Rigidbody2D",
                 "Get or Set a property of a Rigidbody2D component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Rigidbody2DProperty : BaseRigidbodyProperty
    {
        // Serialized by value, and the order up to AttachedColliderCount matches Fungus's. Only append.
        public enum Property
        {
            Position,
            Rotation,
            Velocity,
            AngularVelocity,
            UseAutoMass,
            Mass,
            CenterOfMass,
            WorldCenterOfMass,
            Inertia,
#if UNITY_6000_0_OR_NEWER
            [InspectorName("Linear Damping")]
#endif
            Drag,
#if UNITY_6000_0_OR_NEWER
            [InspectorName("Angular Damping")]
#endif
            AngularDrag,
            GravityScale,
            UseFullKinematicContacts,
            IsKinematic,
            FreezeRotation,
            Simulated,
            AttachedColliderCount,
            BodyType,
            Constraints,
            Interpolation,
            CollisionDetectionMode,
        }

        [SerializeField]
        [FormerlySerializedAs("property")]
        protected Property _property = Property.Position;

        [SerializeField]
        [FormerlySerializedAs("rigidbody2DData")]
        protected RigidbodyTwoDData _rigidbody2DData = new RigidbodyTwoDData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_rigidbody2DData);
        }

        protected override Component Target => _rigidbody2DData.Value;
        protected override string TargetTypeName => nameof(Rigidbody2D);
        protected override IVariable TargetVar => _rigidbody2DData.VarRef;
        protected override string PropertyName => _property.ToString();
        protected override Type PropertyType => TypeOf(_property);
        protected override bool IsReadOnly => IsReadOnlyProperty(_property);
        protected override object ReadProperty() => Read(_rigidbody2DData.Value, _property);

        protected override void WriteProperty(object value) =>
            Write(_rigidbody2DData.Value, _property, value);

        internal static bool IsReadOnlyProperty(Property property)
        {
            return property == Property.WorldCenterOfMass ||
                property == Property.AttachedColliderCount;
        }

        internal static Type TypeOf(Property property)
        {
            switch (property)
            {
                case Property.Position:
                case Property.Velocity:
                case Property.CenterOfMass:
                case Property.WorldCenterOfMass:
                    return typeof(Vector2);
                case Property.UseAutoMass:
                case Property.UseFullKinematicContacts:
                case Property.IsKinematic:
                case Property.FreezeRotation:
                case Property.Simulated:
                    return typeof(bool);
                case Property.AttachedColliderCount:
                case Property.BodyType:
                case Property.Constraints:
                case Property.Interpolation:
                case Property.CollisionDetectionMode:
                    return typeof(int);
                default:
                    return typeof(float);
            }
        }

        internal static object Read(Rigidbody2D body, Property property)
        {
            switch (property)
            {
#if UNITY_6000_0_OR_NEWER
                case Property.Velocity: return body.linearVelocity;
                case Property.Drag: return body.linearDamping;
                case Property.AngularDrag: return body.angularDamping;
#else
                case Property.Velocity: return body.velocity;
                case Property.Drag: return body.drag;
                case Property.AngularDrag: return body.angularDrag;
#endif
                case Property.Position: return body.position;
                case Property.Rotation: return body.rotation;
                case Property.AngularVelocity: return body.angularVelocity;
                case Property.UseAutoMass: return body.useAutoMass;
                case Property.Mass: return body.mass;
                case Property.CenterOfMass: return body.centerOfMass;
                case Property.WorldCenterOfMass: return body.worldCenterOfMass;
                case Property.Inertia: return body.inertia;
                case Property.GravityScale: return body.gravityScale;
                case Property.UseFullKinematicContacts: return body.useFullKinematicContacts;
                // isKinematic is obsolete in Unity 6, so go through bodyType
                case Property.IsKinematic: return body.bodyType == RigidbodyType2D.Kinematic;
                case Property.FreezeRotation: return body.freezeRotation;
                case Property.Simulated: return body.simulated;
                case Property.AttachedColliderCount: return body.attachedColliderCount;
                case Property.BodyType: return (int)body.bodyType;
                case Property.Constraints: return (int)body.constraints;
                case Property.Interpolation: return (int)body.interpolation;
                case Property.CollisionDetectionMode: return (int)body.collisionDetectionMode;
                default: throw new System.ArgumentOutOfRangeException(nameof(property));
            }
        }

        internal static void Write(Rigidbody2D body, Property property, object value)
        {
            switch (property)
            {
#if UNITY_6000_0_OR_NEWER
                case Property.Velocity: body.linearVelocity = (Vector2)value; break;
                case Property.Drag: body.linearDamping = (float)value; break;
                case Property.AngularDrag: body.angularDamping = (float)value; break;
#else
                case Property.Velocity: body.velocity = (Vector2)value; break;
                case Property.Drag: body.drag = (float)value; break;
                case Property.AngularDrag: body.angularDrag = (float)value; break;
#endif
                case Property.Position: body.position = (Vector2)value; break;
                case Property.Rotation: body.rotation = (float)value; break;
                case Property.AngularVelocity: body.angularVelocity = (float)value; break;
                case Property.UseAutoMass: body.useAutoMass = (bool)value; break;
                case Property.Mass: body.mass = (float)value; break;
                case Property.CenterOfMass: body.centerOfMass = (Vector2)value; break;
                case Property.Inertia: body.inertia = (float)value; break;
                case Property.GravityScale: body.gravityScale = (float)value; break;
                case Property.UseFullKinematicContacts: body.useFullKinematicContacts = (bool)value; break;
                case Property.IsKinematic:
                    body.bodyType = (bool)value ?
                        RigidbodyType2D.Kinematic :
                        RigidbodyType2D.Dynamic;
                    break;
                case Property.FreezeRotation: body.freezeRotation = (bool)value; break;
                case Property.Simulated: body.simulated = (bool)value; break;
                case Property.BodyType: body.bodyType = (RigidbodyType2D)(int)value; break;
                case Property.Constraints: body.constraints = (RigidbodyConstraints2D)(int)value; break;
                case Property.Interpolation: body.interpolation = (RigidbodyInterpolation2D)(int)value; break;
                case Property.CollisionDetectionMode:
                    body.collisionDetectionMode = (CollisionDetectionMode2D)(int)value;
                    break;
            }
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Rigidbody2DProperty)successor;
            next._property = (AtMycelia.Hyphlow.Rigidbody2DProperty.Property)(int)_property;
            next._rigidbody2DData = _rigidbody2DData;
        }
#endif
    }
}
