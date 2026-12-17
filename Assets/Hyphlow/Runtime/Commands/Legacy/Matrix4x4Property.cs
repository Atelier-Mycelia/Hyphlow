using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set a property of a Matrix4x4 component
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Matrix4x4Property))]
    [CommandInfo("Property",
                 "Matrix4x4",
                 "Get or Set a property of a Matrix4x4 component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Matrix4x4Property : BaseInOutProperty
    {
        // Serialized by value, in Fungus's order. The elements are in the order of
        // Matrix4x4's indexer. Only append.
        public enum Property
        {
            M00,
            M10,
            M20,
            M30,
            M01,
            M11,
            M21,
            M31,
            M02,
            M12,
            M22,
            M32,
            M03,
            M13,
            M23,
            M33,
            Inverse,
            Transpose,
            Rotation,
            LossyScale,
            IsIdentity,
            Determinant,
        }

        [SerializeField]
        [FormerlySerializedAs("property")]
        protected Property _property;

        [SerializeField]
        [FormerlySerializedAs("matrix4x4Data")]
        protected Matrix4x4Data _matrix4x4Data = new Matrix4x4Data();

        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(float), typeof(bool), typeof(Vector3),
            typeof(Quaternion), typeof(Matrix4x4))]
        protected VariableReference _inOutRef = new VariableReference();

        protected override VariableReference InOutRef => _inOutRef;
        protected override VariableData TargetData => _matrix4x4Data;
        protected override string TargetTypeName => nameof(Matrix4x4);
        protected override string PropertyName => _property.ToString();

        protected override Type PropertyType
        {
            get
            {
                switch (_property)
                {
                    case Property.Inverse:
                    case Property.Transpose:
                        return typeof(Matrix4x4);
                    case Property.Rotation:
                        return typeof(Quaternion);
                    case Property.LossyScale:
                        return typeof(Vector3);
                    case Property.IsIdentity:
                        return typeof(bool);
                    default:
                        return typeof(float);
                }
            }
        }

        // Only the elements can be set
        protected override bool IsReadOnly => _property > Property.M33;

        protected override object ReadProperty()
        {
            Matrix4x4 matrix = _matrix4x4Data.Value;
            switch (_property)
            {
                case Property.Inverse: return matrix.inverse;
                case Property.Transpose: return matrix.transpose;
                case Property.Rotation: return matrix.rotation;
                case Property.LossyScale: return matrix.lossyScale;
                case Property.IsIdentity: return matrix.isIdentity;
                case Property.Determinant: return matrix.determinant;
                default: return matrix[(int)_property];
            }
        }

        protected override void WriteProperty(object value)
        {
            Matrix4x4 target = _matrix4x4Data.Value;
            target[(int)_property] = (float)value;
            _matrix4x4Data.Value = target;
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Matrix4x4Property)successor;
            next._property = (AtMycelia.Hyphlow.Matrix4x4Property.Property)(int)_property;
            next._matrix4x4Data = _matrix4x4Data;
            next._inOutRef = _inOutRef;
        }
#endif
    }
}
