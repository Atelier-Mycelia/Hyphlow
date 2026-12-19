using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set a property of a Color component
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.ColorProperty))]
    [CommandInfo("Property",
                 "Color",
                 "Get or Set a property of a Color component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class ColorProperty : BaseInOutProperty
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum Property
        {
            R,
            G,
            B,
            A,
            Grayscale,
            Linear,
            Gamma,
            MaxColorComponent,
        }

        [SerializeField]
        [FormerlySerializedAs("property")]
        protected Property _property;

        [SerializeField]
        protected ColorData _colorData = new ColorData();

        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(float), typeof(Color))]
        protected VariableReference _inOutRef = new VariableReference();

        // Used to be the target, as a legacy Variable component
        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("colorVar")]
        protected ColorVariable _oldColorVar;

        protected override VariableReference InOutRef => _inOutRef;
        protected override VariableData TargetData => _colorData;
        protected override string TargetTypeName => nameof(Color);
        protected override string PropertyName => _property.ToString();

        protected override Type PropertyType
        {
            get
            {
                bool isColor = _property == Property.Linear || _property == Property.Gamma;
                return isColor ?
                    typeof(Color) :
                    typeof(float);
            }
        }

        protected override bool IsReadOnly => _property > Property.A;

        protected override object ReadProperty()
        {
            Color target = _colorData.Value;
            switch (_property)
            {
                case Property.R: return target.r;
                case Property.G: return target.g;
                case Property.B: return target.b;
                case Property.A: return target.a;
                case Property.Grayscale: return target.grayscale;
                case Property.Linear: return target.linear;
                case Property.Gamma: return target.gamma;
                case Property.MaxColorComponent: return target.maxColorComponent;
                default: throw new System.ArgumentOutOfRangeException(nameof(_property));
            }
        }

        protected override void WriteProperty(object value)
        {
            Color target = _colorData.Value;
            target[(int)_property] = (float)value;
            _colorData.Value = target;
        }

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            CarryOldTarget(ref _oldColorVar);
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.ColorProperty)successor;
            next._property = (AtMycelia.Hyphlow.ColorProperty.Property)(int)_property;
            next._colorData = _colorData;
            next._inOutRef = _inOutRef;
        }
#endif
    }
}
