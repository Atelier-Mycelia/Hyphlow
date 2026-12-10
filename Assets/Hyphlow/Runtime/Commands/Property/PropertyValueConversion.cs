using System.Globalization;
using UnityEngine;
using Type = System.Type;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Moves values between a component's property and a variable whose content type
    /// needn't match it exactly.
    /// </summary>
    internal static class PropertyValueConversion
    {
        internal static bool CanExchange(Type propertyType, Type variableType)
        {
            return TypeUtils.TypesCompatible(propertyType, variableType) ||
                (propertyType == typeof(Quaternion) && HoldsEulerAngles(variableType));
        }

        // The Vector variable type is a Vector4 underneath, so that counts as well as Vector3
        private static bool HoldsEulerAngles(Type variableType)
        {
            return variableType == typeof(Vector3) || variableType == typeof(Vector4);
        }

        // Muscariables unbox to their exact content type, so (for example) a Number
        // variable can't be fed a boxed float without converting it first.
        internal static object ConvertTo(object value, Type targetType)
        {
            if (VectorConversion.TryConvert(value, targetType, out object vector))
            {
                return vector;
            }

            if (targetType == typeof(Quaternion) &&
                VectorConversion.TryConvert(value, typeof(Vector3), out object euler))
            {
                return Quaternion.Euler((Vector3)euler);
            }

            if (value is Quaternion rotation &&
                VectorConversion.TryConvert(rotation.eulerAngles, targetType, out object angles))
            {
                return angles;
            }

            if (targetType.IsPrimitive)
            {
                return System.Convert.ChangeType(value, targetType, CultureInfo.InvariantCulture);
            }

            return value;
        }
    }
}
