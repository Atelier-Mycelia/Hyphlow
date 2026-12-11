using UnityEngine;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Get or Set a property of a Matrix4x4 component
    /// </summary>
    [CommandInfo("Property",
                 "Matrix4x4",
                 "Get or Set a property of a Matrix4x4 component")]
    [AddComponentMenu("")]
    public class Matrix4x4Property : BaseVariableProperty
    {
        // Serialized by value. The elements are in the order of Matrix4x4's indexer.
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

        // Used to be the field itself, which pointed straight at a legacy Variable component
        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("inOutVar")]
        [FormerlySerializedAs("_inOutVar")]
        protected Variable _oldInOutVar;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_matrix4x4Data);
        }

        private bool IsElement => _property <= Property.M33;

        private Type PropertyType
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

        public override void OnEnter()
        {
            string error = GetConfigError();
            if (error != null)
            {
                Debug.LogError($"{nameof(Matrix4x4Property)}: {error}", this);
            }
            else if (getOrSet == GetSet.Get)
            {
                IVariable output = _inOutRef.Variable;
                output.BoxedValue = PropertyValueConversion.ConvertTo(Read(_matrix4x4Data.Value),
                    output.ContentType);
            }
            else
            {
                Matrix4x4 target = _matrix4x4Data.Value;
                target[(int)_property] = (float)PropertyValueConversion.ConvertTo(
                    _inOutRef.Variable.BoxedValue, typeof(float));
                _matrix4x4Data.Value = target;
            }

            Continue();
        }

        private string GetConfigError()
        {
            IVariable inOut = _inOutRef.Variable;
            if (inOut == null)
            {
                return "No variable set to push or pull data to or from";
            }

            if (getOrSet == GetSet.Set && !IsElement)
            {
                return $"{_property} is read-only";
            }

            Type propertyType = PropertyType;
            if (!PropertyValueConversion.CanExchange(propertyType, inOut.ContentType))
            {
                return $"{_property} needs a {propertyType.Name} variable, " +
                    $"not {inOut.ContentType.Name}";
            }

            return null;
        }

        private object Read(Matrix4x4 matrix)
        {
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

        public override string GetSummary()
        {
            string error = GetConfigError();
            if (error != null)
            {
                return $"Error: {error}";
            }

            return $"{getOrSet} {_property}";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_matrix4x4Data.VarRef, variable) ||
                ReferenceEquals(_inOutRef.Variable, variable);
        }

        public override void ApplyBackwardsCompatibility()
        {
            base.ApplyBackwardsCompatibility();

            if (Variable.CanBeLinkedTo(_oldInOutVar))
            {
                _inOutRef.Variable = _oldInOutVar;
                // Fungus-era variables may not have recorded their Flowchart yet
                if (_inOutRef.VarOwner == null)
                {
                    _inOutRef.VarOwner = _oldInOutVar.GetFlowchart();
                }
                _oldInOutVar = null;
            }
        }
    }
}
