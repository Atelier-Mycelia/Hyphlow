using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Quaternion variable type.
    /// </summary>
    [VariableInfo("Physics", "Quaternion", typeof(Quaternion))]
    [AddComponentMenu("")]
    [System.Serializable]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class QuaternionVariable : VariableBase<Quaternion>
    {
        public override bool IsArithmeticSupported(SetOperator setOperator)
        {
            return setOperator == SetOperator.Multiply || base.IsArithmeticSupported(setOperator);
        }

        public override void Apply(SetOperator setOperator, Quaternion value)
        {
            Quaternion local = Value;

            switch (setOperator)
            {
                case SetOperator.Add:
                    Debug.LogWarning("Quarternion Add not supported");
                    break;

                case SetOperator.Subtract:
                    Debug.LogWarning("Quarternion Subtract not supported");
                    break;

                case SetOperator.Multiply:
                    Value = local * value;
                    break;

                case SetOperator.Divide:
                    Debug.LogWarning("Quarternion Divide not supported");
                    break;

                default:
                base.Apply(setOperator, value);
                break;
            }
        }
    }

    /// <summary>
    /// Container for a Quaternion variable reference or constant value. The variable can
    /// also be a Vector3 or Vector (Vector4) one holding Euler angles.
    /// </summary>
    [System.Serializable]
    [VariableData(typeof(Quaternion), typeof(IVariable<Quaternion>))]
    public class QuaternionData : VariableData<Quaternion>
    {
        public QuaternionData() : base(Quaternion.identity) { }

        public QuaternionData(Quaternion startVal) : base(startVal)
        {
        }

        // Where Fungus kept the variable and the constant
        [SerializeField]
        [HideInInspector]
        public QuaternionVariable quaternionRef;

        [SerializeField]
        [HideInInspector]
        public Quaternion quaternionVal;

        protected override Variable LegacyVarRef
        {
            get => quaternionRef;
            set => quaternionRef = value as QuaternionVariable;
        }

        protected override Quaternion LegacyLiteralVal
        {
            get => quaternionVal;
            set => quaternionVal = value;
        }

        public override Quaternion Value
        {
            set
            {
                bool writingToEulerVar = RepresentingVar &&
                    QuaternionMuscariable.HoldsEulerAngles(VarRef.ContentType);
                if (writingToEulerVar)
                {
                    VectorConversion.TryConvert(value.eulerAngles, VarRef.ContentType, out object angles);
                    VarRef.BoxedValue = angles;
                    return;
                }

                base.Value = value;
            }
        }

        public override object BoxedValue
        {
            get => Value;
            set
            {
                if (!CanHoldAsValue(value))
                {
                    throw new System.InvalidCastException($"{nameof(QuaternionData)} cannot hold " +
                        $"{value?.GetType().Name ?? "null"}.");
                }

                Value = ConvertToValue(value);
            }
        }

        protected override bool CanHoldAsValue(object obj)
        {
            return obj != null && QuaternionMuscariable.CanBecomeRotation(obj.GetType());
        }

        protected override Quaternion ConvertToValue(object value)
        {
            return QuaternionMuscariable.ToRotation(value);
        }
    }
}