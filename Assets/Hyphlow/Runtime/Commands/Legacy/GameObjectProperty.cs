using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set a property of a GameObject component
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.GameObjectProperty))]
    [CommandInfo("Property",
                 "GameObject",
                 "Get or Set a property of a GameObject component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class GameObjectProperty : BaseInOutProperty
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum Property
        {
            Transform,
            Layer,
            ActiveSelf,
            ActiveInHierarchy,
            IsStatic,
            Tag,
            GameObject,
        }

        [SerializeField]
        [FormerlySerializedAs("property")]
        protected Property _property;

        [SerializeField]
        protected GameObjectData _gameObjectData = new GameObjectData();

        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(Transform), typeof(int), typeof(bool), typeof(string),
            typeof(GameObject))]
        protected VariableReference _inOutRef = new VariableReference();

        // Used to be the target, as a legacy Variable component
        [SerializeField]
        [HideInInspector]
        [FormerlySerializedAs("gameObjectVar")]
        protected GameObjectVariable _oldGameObjectVar;

        protected override VariableReference InOutRef => _inOutRef;
        protected override VariableData TargetData => _gameObjectData;
        protected override string TargetTypeName => nameof(GameObject);
        protected override string PropertyName => _property.ToString();

        protected override Type PropertyType
        {
            get
            {
                switch (_property)
                {
                    case Property.Transform: return typeof(Transform);
                    case Property.Layer: return typeof(int);
                    case Property.Tag: return typeof(string);
                    case Property.GameObject: return typeof(GameObject);
                    default: return typeof(bool);
                }
            }
        }

        protected override bool IsReadOnly => _property != Property.Layer &&
            _property != Property.IsStatic &&
            _property != Property.Tag;

        protected override object ReadProperty()
        {
            GameObject target = _gameObjectData.Value;
            switch (_property)
            {
                case Property.Transform: return target.transform;
                case Property.Layer: return target.layer;
                case Property.ActiveSelf: return target.activeSelf;
                case Property.ActiveInHierarchy: return target.activeInHierarchy;
                case Property.IsStatic: return target.isStatic;
                case Property.Tag: return target.tag;
                case Property.GameObject: return target;
                default: throw new System.ArgumentOutOfRangeException(nameof(_property));
            }
        }

        protected override void WriteProperty(object value)
        {
            GameObject target = _gameObjectData.Value;
            switch (_property)
            {
                case Property.Layer: target.layer = (int)value; break;
                case Property.IsStatic: target.isStatic = (bool)value; break;
                case Property.Tag: target.tag = (string)value; break;
            }
        }

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            CarryOldTarget(ref _oldGameObjectVar);
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.GameObjectProperty)successor;
            next._property = (AtMycelia.Hyphlow.GameObjectProperty.Property)(int)_property;
            next._gameObjectData = _gameObjectData;
            next._inOutRef = _inOutRef;
        }
#endif
    }
}
