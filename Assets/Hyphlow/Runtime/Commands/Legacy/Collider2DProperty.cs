using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set a property of a Collider2D component
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Collider2DProperty))]
    [CommandInfo("Property",
                 "Collider2D",
                 "Get or Set a property of a Collider2D component")]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Collider2DProperty : BaseInOutProperty
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum Property
        {
            Density,
            IsTrigger,
            UsedByEffector,
            UsedByComposite,
            Offset,
            AttachedRigidbody,
            ShapeCount,
            Friction,
            Bounciness,
        }

        [SerializeField]
        [FormerlySerializedAs("property")]
        protected Property _property;

        [SerializeField]
        [FormerlySerializedAs("collider2DData")]
        protected ColliderTwoDData _collider2DData = new ColliderTwoDData();

        [Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
        [SerializeField]
        [ContentTypeConstraint(typeof(float), typeof(bool), typeof(int), typeof(Vector2),
            typeof(Rigidbody2D))]
        protected VariableReference _inOutRef = new VariableReference();

        protected override VariableReference InOutRef => _inOutRef;
        protected override VariableData TargetData => _collider2DData;
        protected override string TargetTypeName => nameof(Collider2D);
        protected override string PropertyName => _property.ToString();

        protected override Type PropertyType
        {
            get
            {
                switch (_property)
                {
                    case Property.IsTrigger:
                    case Property.UsedByEffector:
                    case Property.UsedByComposite:
                        return typeof(bool);
                    case Property.Offset:
                        return typeof(Vector2);
                    case Property.AttachedRigidbody:
                        return typeof(Rigidbody2D);
                    case Property.ShapeCount:
                        return typeof(int);
                    default:
                        return typeof(float);
                }
            }
        }

        // Friction and bounciness come from the shared physics material
        protected override bool IsReadOnly => _property >= Property.AttachedRigidbody;

        protected override object ReadProperty()
        {
            Collider2D target = _collider2DData.Value;
            switch (_property)
            {
                case Property.Density: return target.density;
                case Property.IsTrigger: return target.isTrigger;
                case Property.UsedByEffector: return target.usedByEffector;
#if UNITY_2023_1_OR_NEWER
                case Property.UsedByComposite:
                    return target.compositeOperation != Collider2D.CompositeOperation.None;
#else
                case Property.UsedByComposite: return target.usedByComposite;
#endif
                case Property.Offset: return target.offset;
                case Property.AttachedRigidbody: return target.attachedRigidbody;
                case Property.ShapeCount: return target.shapeCount;
                case Property.Friction: return target.friction;
                case Property.Bounciness: return target.bounciness;
                default: throw new System.ArgumentOutOfRangeException(nameof(_property));
            }
        }

        protected override void WriteProperty(object value)
        {
            Collider2D target = _collider2DData.Value;
            switch (_property)
            {
                case Property.Density: target.density = (float)value; break;
                case Property.IsTrigger: target.isTrigger = (bool)value; break;
                case Property.UsedByEffector: target.usedByEffector = (bool)value; break;
#if UNITY_2023_1_OR_NEWER
                // Merging is what usedByComposite did before Unity added the other operations
                case Property.UsedByComposite:
                    target.compositeOperation = (bool)value ?
                        Collider2D.CompositeOperation.Merge :
                        Collider2D.CompositeOperation.None;
                    break;
#else
                case Property.UsedByComposite: target.usedByComposite = (bool)value; break;
#endif
                case Property.Offset: target.offset = (Vector2)value; break;
            }
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Physics;
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Collider2DProperty)successor;
            next._property = (AtMycelia.Hyphlow.Collider2DProperty.Property)(int)_property;
            next._collider2DData = _collider2DData;
            next._inOutRef = _inOutRef;
        }
#endif
    }
}
