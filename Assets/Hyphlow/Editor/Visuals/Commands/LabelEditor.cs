using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

namespace AtMycelia.Hyphlow.EditorExt
{
    [CustomEditor (typeof(Legacy.Label))]
    public class LabelEditor : CommandEditor
    {
        protected SerializedProperty _keyProp;
        
        public static void LabelField(SerializedProperty property, 
                                      GUIContent labelText, 
                                      Block block)
        {
            List<string> labelKeys = new List<string>();
            List<Legacy.Label> labelObjects = new List<Legacy.Label>();
            
            labelKeys.Add("<None>");
            labelObjects.Add(null);
            
            Legacy.Label selectedLabel = property.objectReferenceValue as Legacy.Label;

            int index = 0;
            int selectedIndex = 0;
            var commandList = block.CommandList;
            foreach (var command in commandList)
            {
                Legacy.Label label = command as Legacy.Label;
                if (label == null)
                {
                    continue;
                }

                labelKeys.Add(label.Key);
                labelObjects.Add(label);
                
                index++;
                
                if (label == selectedLabel)
                {
                    selectedIndex = index;
                }
            }

            selectedIndex = EditorGUILayout.Popup(labelText.text, selectedIndex, labelKeys.ToArray());

            property.objectReferenceValue = labelObjects[selectedIndex];
        }

        public override void OnEnable()
        {
            base.OnEnable();

            _keyProp = serializedObject.FindProperty("_key");
        }
        
        public override void DrawCommandGUI()
        {
            Legacy.Label t = target as Legacy.Label;

            var flowchart = t.GetFlowchart();
            if (flowchart == null)
            {
                return;
            }
        
            serializedObject.Update();

            EditorGUILayout.PropertyField(_keyProp);

            //keyProp.stringValue = flowchart.GetUniqueLabelKey(keyProp.stringValue, t);
            // ^Not going to enforce a unique key here. The user is supposed to enforce
            // unique keys themselves by setting up a StringVar-holding Flowchart with all the
            // label keys, and then assigning the Legacy.Label Command one of those. With good usage
            // of vars, the user shouldn't run into any duplicate key issues.

            serializedObject.ApplyModifiedProperties();
        }
    }    
}
