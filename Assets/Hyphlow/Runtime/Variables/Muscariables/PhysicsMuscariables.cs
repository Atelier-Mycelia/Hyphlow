using UnityEngine.Serialization;
using System;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Holds a rotation. Vector3s and Vector4s are accepted wherever a Quaternion is,
    /// and read as Euler angles in degrees.
    /// </summary>
    [Serializable]
    [VariableInfo("Physics", "Quaternion", typeof(Quaternion))]
    public class QuaternionMuscariable : Muscariable<Quaternion>
    {
        // The default Quaternion is all zeros, which isn't a rotation
        public QuaternionMuscariable() : base(Quaternion.identity) { }

        public static bool CanBecomeRotation(Type type)
        {
            return type == typeof(Quaternion) || HoldsEulerAngles(type);
        }

        public static bool HoldsEulerAngles(Type type)
        {
            return type == typeof(Vector3) || type == typeof(Vector4);
        }

        public static Quaternion ToRotation(object value)
        {
            switch (value)
            {
                case Vector3 euler: return Quaternion.Euler(euler);
                case Vector4 euler: return Quaternion.Euler(euler.x, euler.y, euler.z);
                case Quaternion rotation:
                    bool allZeros = rotation.x == 0f && rotation.y == 0f &&
                        rotation.z == 0f && rotation.w == 0f;
                    return allZeros ?
                        Quaternion.identity :
                        rotation;
                default: return Quaternion.identity;
            }
        }

        public override bool IsArithmeticSupported(SetOperator setOperator)
        {
            return setOperator == SetOperator.Multiply || base.IsArithmeticSupported(setOperator);
        }

        public override void Apply(SetOperator setOperator, object toApply)
        {
            base.Apply(setOperator, FilterForValueSet(toApply));
        }

        public override void Apply(SetOperator setOperator, Quaternion toApply)
        {
            if (setOperator == SetOperator.Multiply)
            {
                Value = Value * toApply;
                return;
            }

            base.Apply(setOperator, toApply);
        }

        public override bool Evaluate(CompareOperator op, object value)
        {
            return base.Evaluate(op, FilterForValueSet(value));
        }

        // Different components can describe the same rotation, so we compare the angle between
        public override bool Evaluate(CompareOperator op, Quaternion toCompareTo)
        {
            bool sameRotation = Quaternion.Angle(Value, toCompareTo) == 0f;
            switch (op)
            {
                case CompareOperator.Equals: return sameRotation;
                case CompareOperator.NotEquals: return !sameRotation;
                default: return base.Evaluate(op, toCompareTo);
            }
        }

        protected override bool CanHoldAsValue(object obj)
        {
            return obj != null && CanBecomeRotation(obj.GetType());
        }

        protected override object FilterForValueSet(object valueToConvert)
        {
            return CanHoldAsValue(valueToConvert) ?
                ToRotation(valueToConvert) :
                valueToConvert;
        }
    }

    [Serializable]
    [VariableInfo("Physics/ThreeD", "ColliderThreeD", typeof(Collider))]
    [MovedFrom(true, "AtMycelia.Hyphlow", 
        "AtMycelia.Amanita.Core")]
    public class ColliderThreeDMuscariable : Muscariable<Collider>
    {
        // We use SerializeField here (instead of SerializeReference) due to the way
        // Unity manages UnityEngine.Object types. SerializeReference is for other
        // types that:
        // Aren't easy to serialize (like when you have a member var going off an interface)
        // Aren't in the same family tree as UnityEngine.Object
        [SerializeField] [FormerlySerializedAs("colliderRef")]
protected Collider colliderRef;

        [SerializeField] [FormerlySerializedAs("hostGO")]
protected GameObject hostGO; // For ref recovery

        // Optional shadow data for Undo safety & runtime restore
        [SerializeField] [FormerlySerializedAs("cachedCenter")]
protected Vector3 cachedCenter;
        [SerializeField] [FormerlySerializedAs("cachedSize")]
protected Vector3 cachedSize;
        [SerializeField] [FormerlySerializedAs("cachedIsTrigger")]
protected bool cachedIsTrigger;

        public ColliderThreeDMuscariable() { }

        public override Collider Value
        {
            // Saved data can hold the reference in _value alone, which the start value
            // recording would then overwrite with the empty field
            get => colliderRef != null ? colliderRef : _value;
            set
            {
                base.Value = colliderRef = value;
                hostGO = value != null ? value.gameObject : null;
                CacheColliderData(value);
            }
        }

        protected void CacheColliderData(Collider colToCache)
        {
            if (colToCache is BoxCollider box)
            {
                cachedCenter = box.center;
                cachedSize = box.size;
            }
            else if (colToCache is SphereCollider sphere)
            {
                cachedCenter = sphere.center;
                cachedSize = Vector3.one * (sphere.radius * 2f);
            }
            else
            {
                cachedCenter = Vector3.zero;
                cachedSize = Vector3.zero;
            }

            cachedIsTrigger = colToCache != null && colToCache.isTrigger;
        }

        public void RefreshReferenceIfNeeded()
        {
            if (colliderRef == null && hostGO != null)
                colliderRef = hostGO.GetComponent<Collider>();
        }

        // Our reference lives outside _value, which the base class writes straight to, so
        // these two pass the result on to Value
        public override object BoxedValue
        {
            get => Value;
            set
            {
                base.BoxedValue = value;
                Value = _value;
            }
        }

        public override void OnReset()
        {
            base.OnReset();
            Value = _value;
        }

        public override void Apply(SetOperator setOperator, Collider toApply)
        {
            switch (setOperator)
            {
                case SetOperator.Assign:
                    Value = toApply;
                    break;
                default:
                    Debug.LogError($"SetOperator {setOperator} not valid for {ContentType.Name}");
                    break;
            }
        }

        public override bool Evaluate(CompareOperator op, Collider toCompareTo)
        {
            switch (op)
            {
                case CompareOperator.Equals:
                    return Value == toCompareTo;
                case CompareOperator.NotEquals:
                    return Value != toCompareTo;
                default:
                    Debug.LogError($"CompareOperator {op} not supported for {ContentType.Name}");
                    return false;
            }
        }
    }
    
    [Serializable]
    [VariableInfo("Physics/TwoD", "ColliderTwoD", typeof(Collider2D))]
    [MovedFrom(true, "AtMycelia.Hyphlow",
        "AtMycelia.Amanita.Core")]
    public class ColliderTwoDMuscariable : Muscariable<Collider2D>
    {
        [SerializeField] [FormerlySerializedAs("colliderRef")]
protected Collider2D colliderRef;
        [SerializeField] [FormerlySerializedAs("hostGO")]
protected GameObject hostGO;

        [SerializeField] [FormerlySerializedAs("cachedOffset")]
protected Vector2 cachedOffset;
        [SerializeField] [FormerlySerializedAs("cachedSize")]
protected Vector2 cachedSize;
        [SerializeField] [FormerlySerializedAs("cachedIsTrigger")]
protected bool cachedIsTrigger;

        public ColliderTwoDMuscariable() { }

        public override Collider2D Value
        {
            // Saved data can hold the reference in _value alone, which the start value
            // recording would then overwrite with the empty field
            get => colliderRef != null ? colliderRef : _value;
            set
            {
                base.Value = colliderRef = value;

                if (value != null)
                {
                    hostGO = value.gameObject;
                }
                else
                {
                    hostGO = null;
                }

                CacheColliderData(value);
            }
        }

        protected void CacheColliderData(Collider2D colToCache)
        {
            if (colToCache is BoxCollider2D box)
            {
                cachedOffset = box.offset;
                cachedSize = box.size;
            }
            else
            {
                cachedOffset = Vector2.zero;
                cachedSize = Vector2.zero;
            }
            cachedIsTrigger = colToCache != null && colToCache.isTrigger;
        }

        public void RefreshReferenceIfNeeded()
        {
            if (colliderRef == null && hostGO != null)
                colliderRef = hostGO.GetComponent<Collider2D>();
        }

        // Our reference lives outside _value, which the base class writes straight to, so
        // these two pass the result on to Value
        public override object BoxedValue
        {
            get => Value;
            set
            {
                base.BoxedValue = value;
                Value = _value;
            }
        }

        public override void OnReset()
        {
            base.OnReset();
            Value = _value;
        }

        public override void Apply(SetOperator setOperator, Collider2D toApply)
        {
            switch (setOperator)
            {
                case SetOperator.Assign:
                    Value = toApply;
                    break;
                default:
                    Debug.LogError($"SetOperator {setOperator} not valid for {ContentType.Name}");
                    break;
            }
        }

        public override bool Evaluate(CompareOperator op, Collider2D toCompareTo)
        {
            switch (op)
            {
                case CompareOperator.Equals:
                    return Value == toCompareTo;
                case CompareOperator.NotEquals:
                    return Value != toCompareTo;
                default:
                    Debug.LogError($"CompareOperator {op} not supported for {ContentType.Name}");
                    return false;
            }
        }

    }

    [Serializable]
    [VariableInfo("Physics/ThreeD", "RigidbodyThreeD", typeof(Rigidbody))]
    public class RigidbodyThreeDMuscariable : Muscariable<Rigidbody>
    {
        [SerializeField] [FormerlySerializedAs("rigidbodyRef")]
protected Rigidbody rigidbodyRef;
        [SerializeField] [FormerlySerializedAs("hostGO")]
protected GameObject hostGO;
        public RigidbodyThreeDMuscariable() { }
        public override Rigidbody Value
        {
            // Saved data can hold the reference in _value alone, which the start value
            // recording would then overwrite with the empty field
            get => rigidbodyRef != null ? rigidbodyRef : _value;
            set
            {
                base.Value = rigidbodyRef = value;
                if (value != null)
                {
                    hostGO = value.gameObject;
                }
                else
                {
                    hostGO = null;
                }
            }
        }
        public void RefreshReferenceIfNeeded()
        {
            if (rigidbodyRef == null && hostGO != null)
                rigidbodyRef = hostGO.GetComponent<Rigidbody>();
        }
        // Our reference lives outside _value, which the base class writes straight to, so
        // these two pass the result on to Value
        public override object BoxedValue
        {
            get => Value;
            set
            {
                base.BoxedValue = value;
                Value = _value;
            }
        }

        public override void OnReset()
        {
            base.OnReset();
            Value = _value;
        }
        public override void Apply(SetOperator setOperator, Rigidbody toApply)
        {
            switch (setOperator)
            {
                case SetOperator.Assign:
                    Value = toApply;
                    break;
                default:
                    Debug.LogError($"SetOperator {setOperator} not valid for {ContentType.Name}");
                    break;
            }
        }
        public override bool Evaluate(CompareOperator op, Rigidbody toCompareTo)
        {
            switch (op)
            {
                case CompareOperator.Equals:
                    return Value == toCompareTo;
                case CompareOperator.NotEquals:
                    return Value != toCompareTo;
                default:
                    Debug.LogError($"CompareOperator {op} not supported for {ContentType.Name}");
                    return false;
            }
        }
    }

    [Serializable]
    [VariableInfo("Physics/TwoD", "RigidbodyTwoD", typeof(Rigidbody2D))]
    public class RigidbodyTwoDMuscariable : Muscariable<Rigidbody2D>
    {
        [SerializeField] [FormerlySerializedAs("rigidbodyRef")]
protected Rigidbody2D rigidbodyRef;
        [SerializeField] [FormerlySerializedAs("hostGO")]
protected GameObject hostGO;
        public RigidbodyTwoDMuscariable() { }
        public override Rigidbody2D Value
        {
            // Saved data can hold the reference in _value alone, which the start value
            // recording would then overwrite with the empty field
            get => rigidbodyRef != null ? rigidbodyRef : _value;
            set
            {
                base.Value = rigidbodyRef = value;
                if (value != null)
                {
                    hostGO = value.gameObject;
                }
                else
                {
                    hostGO = null;
                }
            }
        }
        public void RefreshReferenceIfNeeded()
        {
            if (rigidbodyRef == null && hostGO != null)
                rigidbodyRef = hostGO.GetComponent<Rigidbody2D>();
        }
        // Our reference lives outside _value, which the base class writes straight to, so
        // these two pass the result on to Value
        public override object BoxedValue
        {
            get => Value;
            set
            {
                base.BoxedValue = value;
                Value = _value;
            }
        }

        public override void OnReset()
        {
            base.OnReset();
            Value = _value;
        }
        public override void Apply(SetOperator setOperator, Rigidbody2D toApply)
        {
            switch (setOperator)
            {
                case SetOperator.Assign:
                    Value = toApply;
                    break;
                default:
                    Debug.LogError($"SetOperator {setOperator} not valid for {ContentType.Name}");
                    break;
            }
        }
        public override bool Evaluate(CompareOperator op, Rigidbody2D toCompareTo)
        {
            switch (op)
            {
                case CompareOperator.Equals:
                    return Value == toCompareTo;
                case CompareOperator.NotEquals:
                    return Value != toCompareTo;
                default:
                    Debug.LogError($"CompareOperator {op} not supported for {ContentType.Name}");
                    return false;
            }
        }
    }

    // Collisions only exist at runtime (an event handler fills these in), and Unity can't
    // save them, so these have nothing to show or keep in the editor.

    [Serializable]
    [VariableInfo("Physics/ThreeD", "CollisionThreeD", typeof(UnityEngine.Collision))]
    public class CollisionThreeDMuscariable : Muscariable<UnityEngine.Collision>
    { }

    [Serializable]
    [VariableInfo("Physics/TwoD", "CollisionTwoD", typeof(Collision2D))]
    public class CollisionTwoDMuscariable : Muscariable<Collision2D>
    { }

    [Serializable]
    [VariableInfo("Physics/ThreeD", "ControllerColliderHit", typeof(ControllerColliderHit))]
    public class ControllerColliderHitMuscariable : Muscariable<ControllerColliderHit>
    { }
}
