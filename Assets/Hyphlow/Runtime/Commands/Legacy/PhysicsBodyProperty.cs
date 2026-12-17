using UnityEngine;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set a property of either a Rigidbody or a Rigidbody2D component.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.PhysicsBodyProperty))]
    [CommandInfo("Property",
                 "Physics Body",
                 "Get or Set a property of a Rigidbody or Rigidbody2D component")]
    [AddComponentMenu("")]
    public class PhysicsBodyProperty : BaseRigidbodyProperty
    {
        public enum Dimension
        {
            ThreeD,
            TwoD,
        }

        [SerializeField]
        protected Dimension _dimension = Dimension.ThreeD;

        [SerializeField]
        protected RigidbodyProperty.Property _property = RigidbodyProperty.Property.Velocity;

        [SerializeField]
        protected Rigidbody2DProperty.Property _property2D = Rigidbody2DProperty.Property.Velocity;

        [SerializeField]
        protected RigidbodyThreeDData _rigidbodyData = new RigidbodyThreeDData();

        [SerializeField]
        protected RigidbodyTwoDData _rigidbody2DData = new RigidbodyTwoDData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_rigidbodyData);
            _variableDataCache.Add(_rigidbody2DData);
        }

        private bool Is3D => _dimension == Dimension.ThreeD;

        protected override Component Target => Is3D ?
            (Component)_rigidbodyData.Value :
            _rigidbody2DData.Value;

        protected override string TargetTypeName => Is3D ?
            nameof(Rigidbody) :
            nameof(Rigidbody2D);

        protected override IVariable TargetVar => Is3D ?
            _rigidbodyData.VarRef :
            _rigidbody2DData.VarRef;

        protected override string PropertyName => Is3D ?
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

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.PhysicsBodyProperty)successor;
            next._dimension = (AtMycelia.Hyphlow.PhysicsBodyProperty.Dimension)(int)_dimension;
            next._property = (AtMycelia.Hyphlow.RigidbodyProperty.Property)(int)_property;
            next._property2D = (AtMycelia.Hyphlow.Rigidbody2DProperty.Property)(int)_property2D;
            next._rigidbodyData = _rigidbodyData;
            next._rigidbody2DData = _rigidbody2DData;
        }
#endif
    }
}
