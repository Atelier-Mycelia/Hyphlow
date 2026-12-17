using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Get or Set a property of a Material component
    /// </summary>
    [Serializable]
    [CommandInfo("Property",
                 "Material",
                 "Get or Set a property of a Material component", priority: 1)]
    public class MaterialProperty : InOutPropertyHyphommand
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum Property
        {
            Color,
            MainTexture,
            MainTextureOffset,
            MainTextureScale,
            RenderQueue,
            DoubleSidedGI,
            EnableInstancing,
            PassCount,
        }

        [SerializeField]
        protected internal Property _property;

        [SerializeField]
        protected internal MaterialData _materialData = new MaterialData();

        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(Color), typeof(Texture), typeof(Vector2), typeof(int),
            typeof(bool))]
        protected internal VariableReference _inOutRef = new VariableReference();

        protected override VariableReference InOutRef => _inOutRef;
        protected override VariableData TargetData => _materialData;
        protected override string TargetTypeName => nameof(Material);
        protected override string PropertyName => _property.ToString();

        protected override Type PropertyType
        {
            get
            {
                switch (_property)
                {
                    case Property.Color: return typeof(Color);
                    case Property.MainTexture: return typeof(Texture);
                    case Property.MainTextureOffset:
                    case Property.MainTextureScale:
                        return typeof(Vector2);
                    case Property.RenderQueue:
                    case Property.PassCount:
                        return typeof(int);
                    default: return typeof(bool);
                }
            }
        }

        protected override bool IsReadOnly => _property == Property.PassCount;

        protected override object ReadProperty()
        {
            Material target = _materialData.Value;
            switch (_property)
            {
                case Property.Color: return target.color;
                case Property.MainTexture: return target.mainTexture;
                case Property.MainTextureOffset: return target.mainTextureOffset;
                case Property.MainTextureScale: return target.mainTextureScale;
                case Property.RenderQueue: return target.renderQueue;
                case Property.DoubleSidedGI: return target.doubleSidedGI;
                case Property.EnableInstancing: return target.enableInstancing;
                case Property.PassCount: return target.passCount;
                default: throw new System.ArgumentOutOfRangeException(nameof(_property));
            }
        }

        protected override void WriteProperty(object value)
        {
            Material target = _materialData.Value;
            switch (_property)
            {
                case Property.Color: target.color = (Color)value; break;
                case Property.MainTexture: target.mainTexture = (Texture)value; break;
                case Property.MainTextureOffset: target.mainTextureOffset = (Vector2)value; break;
                case Property.MainTextureScale: target.mainTextureScale = (Vector2)value; break;
                case Property.RenderQueue: target.renderQueue = (int)value; break;
                case Property.DoubleSidedGI: target.doubleSidedGI = (bool)value; break;
                case Property.EnableInstancing: target.enableInstancing = (bool)value; break;
            }
        }
    }
}
