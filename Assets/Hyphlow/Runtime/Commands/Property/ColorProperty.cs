using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Get or Set a property of a Color component
    /// </summary>
    [Serializable]
    [CommandInfo("Property",
                 "Color",
                 "Get or Set a property of a Color component", priority: 1)]
    public class ColorProperty : InOutPropertyHyphommand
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
        protected internal Property _property;

        [SerializeField]
        protected internal ColorData _colorData = new ColorData();

        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(float), typeof(Color))]
        protected internal VariableReference _inOutRef = new VariableReference();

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
    }
}
