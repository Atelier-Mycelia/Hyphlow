using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// Draws an <see cref="AnyVariableAndDataPair"/> that an operation is done with (see
    /// <see cref="VariableOperationAttribute"/>): the variable, then only the operations that
    /// variable supports, then the value to use.
    /// </summary>
    [CustomPropertyDrawer(typeof(VariableOperationAttribute))]
    public class VariableOperationDrawer : PropertyDrawer
    {
        private const float Gap = 2f;

        private static readonly GUIContent VariableLabel = new GUIContent("Var to Set");
        private static readonly GUIContent OperationLabel =
            new GUIContent("Operation", "Arithmetic operator to use");
        private static readonly GUIContent ValueLabel = new GUIContent("Value to Apply");

        private static readonly SetOperator[] Operators =
        {
            SetOperator.Assign,
            SetOperator.Negate,
            SetOperator.Add,
            SetOperator.Subtract,
            SetOperator.Multiply,
            SetOperator.Divide
        };

        public override float GetPropertyHeight(SerializedProperty pair, GUIContent label)
        {
            SerializedProperty variableRef = pair.FindPropertyRelative("_varRef");
            float height = EditorGUI.GetPropertyHeight(variableRef, VariableLabel) + Gap;

            IVariable variable = ResolveVariable(variableRef);
            height += variable == null ?
                EditorGUIUtility.singleLineHeight * 2f :
                EditorGUIUtility.singleLineHeight;
            height += Gap;

            SerializedProperty data = pair.FindPropertyRelative("_data");
            if (variable != null && data != null)
            {
                height += EditorGUI.GetPropertyHeight(data, ValueLabel, true) + Gap;
            }

            return height;
        }

        public override void OnGUI(Rect position, SerializedProperty pair, GUIContent label)
        {
            SerializedProperty variableRef = pair.FindPropertyRelative("_varRef");
            AssignOwnerIfMissing(pair, variableRef);

            Rect row = new Rect(position.x, position.y, position.width,
                EditorGUI.GetPropertyHeight(variableRef, VariableLabel));
            EditorGUI.PropertyField(row, variableRef, VariableLabel);
            row.y += row.height + Gap;

            IVariable variable = ResolveVariable(variableRef);
            if (variable == null)
            {
                row.height = EditorGUIUtility.singleLineHeight * 2f;
                EditorGUI.HelpBox(row, "Select a variable to see available operations.",
                    MessageType.Info);
                return;
            }

            row.height = EditorGUIUtility.singleLineHeight;
            DrawOperator(row, pair, variable);
            row.y += row.height + Gap;

            SerializedProperty data = pair.FindPropertyRelative("_data");
            if (data == null)
            {
                return;
            }

            EnsureDataFitsVariable(data, variable);
            row.height = EditorGUI.GetPropertyHeight(data, ValueLabel, true);
            EditorGUI.PropertyField(row, data, ValueLabel, true);
        }

        // The Flowchart owns the variable unless another source was picked
        private static void AssignOwnerIfMissing(SerializedProperty pair, SerializedProperty variableRef)
        {
            SerializedProperty owner = variableRef.FindPropertyRelative("_owningSource");
            var block = pair.serializedObject.targetObject as Block;
            Flowchart flowchart = block != null ?
                block.ParentFlowchart :
                null;
            if (owner != null && owner.objectReferenceValue == null && flowchart != null)
            {
                owner.objectReferenceValue = flowchart;
            }
        }

        // Read from the saved fields, so nothing gets boxed while drawing
        private static IVariable ResolveVariable(SerializedProperty variableRef)
        {
            SerializedProperty owner = variableRef.FindPropertyRelative("_owningSource");
            SerializedProperty itemId = variableRef.FindPropertyRelative("_itemId");
            if (owner == null || itemId == null || owner.objectReferenceValue == null)
            {
                return null;
            }

            var source = owner.objectReferenceValue as IVariableSource;
            return source?.GetVariable((byte)itemId.intValue);
        }

        private void DrawOperator(Rect row, SerializedProperty pair, IVariable variable)
        {
            SerializedProperty operatorProp = OperatorPropertyOf(pair);
            var names = new List<GUIContent>();
            var values = new List<SetOperator>();
            foreach (SetOperator op in Operators)
            {
                if (Supports(variable, op))
                {
                    names.Add(new GUIContent(VariableUtil.GetSetOperatorDescription(op)));
                    values.Add(op);
                }
            }

            if (operatorProp == null || values.Count == 0)
            {
                EditorGUI.LabelField(row, OperationLabel,
                    new GUIContent("No supported operations for this variable"));
                return;
            }

            int current = Math.Max(0, values.IndexOf((SetOperator)operatorProp.intValue));
            int chosen = EditorGUI.Popup(row, OperationLabel, current, names.ToArray());
            operatorProp.intValue = (int)values[chosen];
        }

        private SerializedProperty OperatorPropertyOf(SerializedProperty pair)
        {
            var attr = (VariableOperationAttribute)attribute;
            string path = pair.propertyPath;
            string parentPath = path.Substring(0, path.Length - pair.name.Length);
            return pair.serializedObject.FindProperty(parentPath + attr.OperatorField);
        }

        private static bool Supports(IVariable variable, SetOperator op)
        {
            if (op == SetOperator.Assign)
            {
                return true;
            }

            if (op == SetOperator.Negate && variable.ContentType == typeof(bool))
            {
                return true;
            }

            return variable.IsArithmeticSupported(op);
        }

        // The value has to be of a type the variable can take. Picking another variable
        // leaves the old kind of data behind otherwise.
        private static void EnsureDataFitsVariable(SerializedProperty data, IVariable variable)
        {
            SerializedProperty inner = data.FindPropertyRelative("_data");
            if (inner == null)
            {
                return;
            }

            var current = inner.managedReferenceValue as IVariableData;
            bool compatible = current != null &&
                TypeUtils.TypesCompatible(current.ContentType, variable.ContentType);
            bool eulerForQuaternion = variable is QuaternionMuscariable &&
                current?.VarRef != null &&
                QuaternionMuscariable.HoldsEulerAngles(current.ContentType);
            if (compatible || eulerForQuaternion)
            {
                return;
            }

            Type wanted = VariableDataTypeRegistry.CreateForVar(variable.GetType())?.GetType();
            if (wanted != null)
            {
                inner.managedReferenceValue = Activator.CreateInstance(wanted);
            }
        }
    }
}
