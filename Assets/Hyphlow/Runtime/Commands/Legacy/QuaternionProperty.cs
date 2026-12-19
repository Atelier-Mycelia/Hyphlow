using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set a property of a Quaternion
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.QuaternionProperty))]
    [CommandInfo("Property",
                 "Quaternion",
                 "Get or Set a property of a Quaternion component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class QuaternionProperty : BaseInOutProperty
    {
        // Serialized by value, in Fungus's order. X to W are in the order of Quaternion's
        // indexer. Only append.
        public enum Property
        {
            X,
            Y,
            Z,
            W,
            EulerAngles,
            Normalized,
        }

        [SerializeField]
        [FormerlySerializedAs("property")]
        protected Property _property;

        [SerializeField]
        [FormerlySerializedAs("quaternionData")]
        protected QuaternionData _quaternionData = new QuaternionData();

        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(float), typeof(Vector3), typeof(Vector4), typeof(Quaternion))]
        protected VariableReference _inOutRef = new VariableReference();

        protected override VariableReference InOutRef => _inOutRef;
        protected override VariableData TargetData => _quaternionData;
        protected override string TargetTypeName => nameof(Quaternion);
        protected override string PropertyName => _property.ToString();

        protected override Type PropertyType
        {
            get
            {
                switch (_property)
                {
                    case Property.EulerAngles: return typeof(Vector3);
                    case Property.Normalized: return typeof(Quaternion);
                    default: return typeof(float);
                }
            }
        }

        protected override bool IsReadOnly => _property == Property.Normalized;

        protected override object ReadProperty()
        {
            Quaternion target = _quaternionData.Value;
            switch (_property)
            {
                case Property.EulerAngles: return target.eulerAngles;
                case Property.Normalized: return target.normalized;
                default: return target[(int)_property];
            }
        }

        protected override void WriteProperty(object value)
        {
            Quaternion target = _quaternionData.Value;
            if (_property == Property.EulerAngles)
            {
                target.eulerAngles = (Vector3)value;
            }
            else
            {
                target[(int)_property] = (float)value;
            }
            _quaternionData.Value = target;
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.QuaternionProperty)successor;
            next._property = (AtMycelia.Hyphlow.QuaternionProperty.Property)(int)_property;
            next._quaternionData = _quaternionData;
            next._inOutRef = _inOutRef;
        }
#endif
    }
}
