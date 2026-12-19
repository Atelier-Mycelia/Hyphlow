using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set a property of a Rigidbody component.
    /// Enum-typed properties (constraints, interpolation, etc.) are exchanged as ints.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.RigidbodyProperty))]
    [CommandInfo("Property",
                 "Rigidbody",
                 "Get or Set a property of a Rigidbody component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class RigidbodyProperty : BaseRigidbodyProperty
    {
        // Serialized by value, and the order up to MaxAngularVelocity matches Fungus's. Only append.
        public enum Property
        {
            Velocity,
            AngularVelocity,
#if UNITY_6000_0_OR_NEWER
            [InspectorName("Linear Damping")]
#endif
            Drag,
#if UNITY_6000_0_OR_NEWER
            [InspectorName("Angular Damping")]
#endif
            AngularDrag,
            Mass,
            UseGravity,
            MaxDepenetrationVelocity,
            IsKinematic,
            FreezeRotation,
            CenterOfMass,
            WorldCenterOfMass,
            InertiaTensorRotation,
            InertiaTensor,
            DetectCollisions,
            Position,
            Rotation,
            SolverIterations,
            SolverVelocityIterations,
            SleepThreshold,
            MaxAngularVelocity,
            MaxLinearVelocity,
            Constraints,
            Interpolation,
            CollisionDetectionMode,
        }

        [SerializeField]
        [FormerlySerializedAs("property")]
        protected Property _property = Property.Velocity;

        [SerializeField]
        [FormerlySerializedAs("rigidbodyData")]
        protected RigidbodyThreeDData _rigidbodyData = new RigidbodyThreeDData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_rigidbodyData);
        }

        protected override Component Target => _rigidbodyData.Value;
        protected override string TargetTypeName => nameof(Rigidbody);
        protected override IVariable TargetVar => _rigidbodyData.VarRef;
        protected override string PropertyName => _property.ToString();
        protected override Type PropertyType => TypeOf(_property);
        protected override bool IsReadOnly => IsReadOnlyProperty(_property);
        protected override object ReadProperty() => Read(_rigidbodyData.Value, _property);

        protected override void WriteProperty(object value) =>
            Write(_rigidbodyData.Value, _property, value);

        internal static bool IsReadOnlyProperty(Property property)
        {
            return property == Property.WorldCenterOfMass;
        }

        internal static Type TypeOf(Property property)
        {
            switch (property)
            {
                case Property.Velocity:
                case Property.AngularVelocity:
                case Property.CenterOfMass:
                case Property.WorldCenterOfMass:
                case Property.InertiaTensor:
                case Property.Position:
                    return typeof(Vector3);
                case Property.InertiaTensorRotation:
                case Property.Rotation:
                    return typeof(Quaternion);
                case Property.UseGravity:
                case Property.IsKinematic:
                case Property.FreezeRotation:
                case Property.DetectCollisions:
                    return typeof(bool);
                case Property.SolverIterations:
                case Property.SolverVelocityIterations:
                case Property.Constraints:
                case Property.Interpolation:
                case Property.CollisionDetectionMode:
                    return typeof(int);
                default:
                    return typeof(float);
            }
        }

        internal static object Read(Rigidbody body, Property property)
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
                case Property.AngularVelocity: return body.angularVelocity;
                case Property.Mass: return body.mass;
                case Property.UseGravity: return body.useGravity;
                case Property.MaxDepenetrationVelocity: return body.maxDepenetrationVelocity;
                case Property.IsKinematic: return body.isKinematic;
                case Property.FreezeRotation: return body.freezeRotation;
                case Property.CenterOfMass: return body.centerOfMass;
                case Property.WorldCenterOfMass: return body.worldCenterOfMass;
                case Property.InertiaTensorRotation: return body.inertiaTensorRotation;
                case Property.InertiaTensor: return body.inertiaTensor;
                case Property.DetectCollisions: return body.detectCollisions;
                case Property.Position: return body.position;
                case Property.Rotation: return body.rotation;
                case Property.SolverIterations: return body.solverIterations;
                case Property.SolverVelocityIterations: return body.solverVelocityIterations;
                case Property.SleepThreshold: return body.sleepThreshold;
                case Property.MaxAngularVelocity: return body.maxAngularVelocity;
                case Property.MaxLinearVelocity: return body.maxLinearVelocity;
                case Property.Constraints: return (int)body.constraints;
                case Property.Interpolation: return (int)body.interpolation;
                case Property.CollisionDetectionMode: return (int)body.collisionDetectionMode;
                default: throw new System.ArgumentOutOfRangeException(nameof(property));
            }
        }

        internal static void Write(Rigidbody body, Property property, object value)
        {
            switch (property)
            {
#if UNITY_6000_0_OR_NEWER
                case Property.Velocity: body.linearVelocity = (Vector3)value; break;
                case Property.Drag: body.linearDamping = (float)value; break;
                case Property.AngularDrag: body.angularDamping = (float)value; break;
#else
                case Property.Velocity: body.velocity = (Vector3)value; break;
                case Property.Drag: body.drag = (float)value; break;
                case Property.AngularDrag: body.angularDrag = (float)value; break;
#endif
                case Property.AngularVelocity: body.angularVelocity = (Vector3)value; break;
                case Property.Mass: body.mass = (float)value; break;
                case Property.UseGravity: body.useGravity = (bool)value; break;
                case Property.MaxDepenetrationVelocity: body.maxDepenetrationVelocity = (float)value; break;
                case Property.IsKinematic: body.isKinematic = (bool)value; break;
                case Property.FreezeRotation: body.freezeRotation = (bool)value; break;
                case Property.CenterOfMass: body.centerOfMass = (Vector3)value; break;
                case Property.InertiaTensorRotation: body.inertiaTensorRotation = (Quaternion)value; break;
                case Property.InertiaTensor: body.inertiaTensor = (Vector3)value; break;
                case Property.DetectCollisions: body.detectCollisions = (bool)value; break;
                case Property.Position: body.position = (Vector3)value; break;
                case Property.Rotation: body.rotation = (Quaternion)value; break;
                case Property.SolverIterations: body.solverIterations = (int)value; break;
                case Property.SolverVelocityIterations: body.solverVelocityIterations = (int)value; break;
                case Property.SleepThreshold: body.sleepThreshold = (float)value; break;
                case Property.MaxAngularVelocity: body.maxAngularVelocity = (float)value; break;
                case Property.MaxLinearVelocity: body.maxLinearVelocity = (float)value; break;
                case Property.Constraints: body.constraints = (RigidbodyConstraints)(int)value; break;
                case Property.Interpolation: body.interpolation = (RigidbodyInterpolation)(int)value; break;
                case Property.CollisionDetectionMode:
                    body.collisionDetectionMode = (CollisionDetectionMode)(int)value;
                    break;
            }
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.RigidbodyProperty)successor;
            next._property = (AtMycelia.Hyphlow.RigidbodyProperty.Property)(int)_property;
            next._rigidbodyData = _rigidbodyData;
        }
#endif
    }
}
