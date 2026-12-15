using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// Copies saved values from one <see cref="SerializedProperty"/> to another, even when
    /// they belong to different types: nested fields are matched by name (the fields of managed
    /// references included), and enums by their underlying value. Unity only copies between
    /// properties of the very same type.
    /// </summary>
    public static class SerializedPropertyCopier
    {
        /// <summary>
        /// Copies <paramref name="from"/>'s value into <paramref name="to"/>. Returns false if
        /// part of it couldn't be copied, saying why for each in <paramref name="problems"/> if
        /// it's given. Fields that only one side has are skipped without being a problem; that
        /// is what makes copying between different types useful. The caller applies the
        /// changes.
        /// </summary>
        public static bool Copy(SerializedProperty from, SerializedProperty to,
            List<string> problems = null, Action flush = null)
        {
            if (IsComposite(from) && IsComposite(to))
            {
                // A managed reference's fields are copied into the destination's
                MatchManagedReference(from, to, flush);
                return CopyChildren(from, to, problems, flush);
            }

            if (from.propertyType != to.propertyType)
            {
                problems?.Add($"'{from.propertyPath}' is {from.propertyType} but " +
                    $"'{to.propertyPath}' is {to.propertyType}.");
                return false;
            }

            if (from.isArray && from.propertyType != SerializedPropertyType.String)
            {
                return CopyArray(from, to, problems, flush);
            }

            switch (from.propertyType)
            {
                case SerializedPropertyType.Integer:
                    to.longValue = from.longValue;
                    return true;
                case SerializedPropertyType.Enum:
                    // intValue is the underlying value, so it carries over between enum types
                    to.intValue = from.intValue;
                    return true;
                case SerializedPropertyType.LayerMask:
                    to.intValue = from.intValue;
                    return true;
                case SerializedPropertyType.Boolean:
                    to.boolValue = from.boolValue;
                    return true;
                case SerializedPropertyType.Float:
                    to.doubleValue = from.doubleValue;
                    return true;
                case SerializedPropertyType.String:
                    to.stringValue = from.stringValue;
                    return true;
                case SerializedPropertyType.Color:
                    to.colorValue = from.colorValue;
                    return true;
                case SerializedPropertyType.ObjectReference:
                    to.objectReferenceValue = from.objectReferenceValue;
                    return true;
                case SerializedPropertyType.Vector2:
                    to.vector2Value = from.vector2Value;
                    return true;
                case SerializedPropertyType.Vector3:
                    to.vector3Value = from.vector3Value;
                    return true;
                case SerializedPropertyType.Vector4:
                    to.vector4Value = from.vector4Value;
                    return true;
                case SerializedPropertyType.Vector2Int:
                    to.vector2IntValue = from.vector2IntValue;
                    return true;
                case SerializedPropertyType.Vector3Int:
                    to.vector3IntValue = from.vector3IntValue;
                    return true;
                case SerializedPropertyType.Quaternion:
                    to.quaternionValue = from.quaternionValue;
                    return true;
                case SerializedPropertyType.Rect:
                    to.rectValue = from.rectValue;
                    return true;
                case SerializedPropertyType.Bounds:
                    to.boundsValue = from.boundsValue;
                    return true;
                case SerializedPropertyType.AnimationCurve:
                    to.animationCurveValue = from.animationCurveValue;
                    return true;
                default:
                    problems?.Add($"'{from.propertyPath}' is {from.propertyType}, which " +
                        "can't be copied.");
                    return false;
            }
        }

        private static bool IsComposite(SerializedProperty property)
        {
            bool isArray = property.isArray && property.propertyType != SerializedPropertyType.String;
            return !isArray && (property.propertyType == SerializedPropertyType.Generic ||
                property.propertyType == SerializedPropertyType.ManagedReference);
        }

        // The destination's fields can't be reached until it holds an instance of the source's
        // type, and Unity only shows that instance once the change has been applied
        private static void MatchManagedReference(SerializedProperty from, SerializedProperty to,
            Action flush)
        {
            bool bothManaged = from.propertyType == SerializedPropertyType.ManagedReference &&
                to.propertyType == SerializedPropertyType.ManagedReference;
            object source = bothManaged ? from.managedReferenceValue : null;
            if (source == null)
            {
                return;
            }

            if (to.managedReferenceValue?.GetType() == source.GetType())
            {
                return;
            }

            to.managedReferenceValue = Activator.CreateInstance(source.GetType());
            if (flush != null)
            {
                flush();
                return;
            }

            to.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            to.serializedObject.Update();
        }

        private static bool CopyChildren(SerializedProperty from, SerializedProperty to,
            List<string> problems, Action flush)
        {
            bool allCopied = true;
            SerializedProperty child = from.Copy();
            SerializedProperty end = from.GetEndProperty();
            int childDepth = from.depth + 1;

            // Next(true) steps into the first child; after that Next(false) walks the siblings
            bool hasMore = child.Next(true);
            while (hasMore && !SerializedProperty.EqualContents(child, end))
            {
                if (child.depth == childDepth)
                {
                    SerializedProperty counterpart = to.FindPropertyRelative(child.name);
                    if (counterpart != null)
                    {
                        allCopied &= Copy(child, counterpart, problems, flush);
                    }
                }

                hasMore = child.Next(false);
            }

            return allCopied;
        }

        private static bool CopyArray(SerializedProperty from, SerializedProperty to,
            List<string> problems, Action flush)
        {
            to.arraySize = from.arraySize;
            bool allCopied = true;
            for (int i = 0; i < from.arraySize; i++)
            {
                allCopied &= Copy(from.GetArrayElementAtIndex(i), to.GetArrayElementAtIndex(i),
                    problems, flush);
            }

            return allCopied;
        }
    }
}
