using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set a property of a Material component
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.MaterialProperty))]
    [CommandInfo("Property",
                 "Material",
                 "Get or Set a property of a Material component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class MaterialProperty : BaseInOutProperty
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
        [FormerlySerializedAs("property")]
        protected Property _property;

        [SerializeField]
        protected MaterialData _materialData = new MaterialData();

        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(Color), typeof(Texture), typeof(Vector2), typeof(int),
            typeof(bool))]
        protected VariableReference _inOutRef = new VariableReference();

        // Used to be the target, as a legacy Variable component
        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("materialVar")]
        protected MaterialVariable _oldMaterialVar;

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

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            CarryOldTarget(ref _oldMaterialVar);
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.MaterialProperty)successor;
            next._property = (AtMycelia.Hyphlow.MaterialProperty.Property)(int)_property;
            next._materialData = _materialData;
            next._inOutRef = _inOutRef;
        }
#endif
    }
}
