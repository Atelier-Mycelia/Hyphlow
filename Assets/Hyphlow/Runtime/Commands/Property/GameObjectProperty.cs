using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Get or Set a property of a GameObject component
    /// </summary>
    [Serializable]
    [CommandInfo("Property",
                 "GameObject",
                 "Get or Set a property of a GameObject component", priority: 1)]
    public class GameObjectProperty : InOutPropertyHyphommand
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
        protected internal Property _property;

        [SerializeField]
        protected internal GameObjectData _gameObjectData = new GameObjectData();

        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(Transform), typeof(int), typeof(bool), typeof(string),
            typeof(GameObject))]
        protected internal VariableReference _inOutRef = new VariableReference();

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
    }
}
