using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Get or Set a property of either a Rigidbody or a Rigidbody2D component.
    /// </summary>
    [Serializable]
    [CommandInfo("Property",
                 "Physics Body",
                 "Get or Set a property of a Rigidbody or Rigidbody2D component", priority: 1)]
    public class PhysicsBodyProperty : RigidbodyPropertyHyphommand
    {
        public enum Dimension
        {
            ThreeD,
            TwoD,
        }

        [SerializeField]
        protected internal Dimension _dimension = Dimension.ThreeD;

        [SerializeField]
        protected internal RigidbodyProperty.Property _property = RigidbodyProperty.Property.Velocity;

        [SerializeField]
        protected internal Rigidbody2DProperty.Property _property2D = Rigidbody2DProperty.Property.Velocity;

        [SerializeField]
        protected internal RigidbodyThreeDData _rigidbodyData = new RigidbodyThreeDData();

        [SerializeField]
        protected internal RigidbodyTwoDData _rigidbody2DData = new RigidbodyTwoDData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            // The base adds the one in use
            _variableDataCache.Add(Is3D ? (VariableData)_rigidbody2DData : _rigidbodyData);
        }

        private bool Is3D => _dimension == Dimension.ThreeD;

        protected override VariableData TargetData => Is3D ?
            (VariableData)_rigidbodyData :
            _rigidbody2DData;

        protected override string TargetTypeName => Is3D ?
            nameof(Rigidbody) :
            nameof(Rigidbody2D);

        protected override string RawPropertyName => Is3D ?
            _property.ToString() :
            _property2D.ToString();

        protected override Type PropertyType => Is3D ?
            RigidbodyProperty.TypeOf(_property) :
            Rigidbody2DProperty.TypeOf(_property2D);

        protected override bool IsReadOnly => Is3D ?
            RigidbodyProperty.IsReadOnlyProperty(_property) :
            Rigidbody2DProperty.IsReadOnlyProperty(_property2D);

        protected override object ReadProperty() => Is3D ?
            RigidbodyProperty.Read(_rigidbodyData.Value, _property) :
            Rigidbody2DProperty.Read(_rigidbody2DData.Value, _property2D);

        protected override void WriteProperty(object value)
        {
            if (Is3D)
            {
                RigidbodyProperty.Write(_rigidbodyData.Value, _property, value);
            }
            else
            {
                Rigidbody2DProperty.Write(_rigidbody2DData.Value, _property2D, value);
            }
        }

        public override bool IsPropertyVisible(string propertyName)
        {
            switch (propertyName)
            {
                case nameof(_property):
                case nameof(_rigidbodyData):
                    return Is3D;
                case nameof(_property2D):
                case nameof(_rigidbody2DData):
                    return !Is3D;
                default:
                    return true;
            }
        }
    }
}
