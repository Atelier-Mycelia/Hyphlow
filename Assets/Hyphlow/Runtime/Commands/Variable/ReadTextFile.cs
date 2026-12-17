using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Reads in a text file and stores the contents in a string variable.
    /// </summary>
    [Serializable]
    [CommandInfo("Variable",
                 "Read Text File",
                 "Reads in a text file and stores the contents in a string variable",
                 priority: 1)]
    public class ReadTextFile : Hyphommand
    {
        [Tooltip("Text file to read into the string variable")]
        [SerializeField] protected internal TextAsset _textFile;

        [Tooltip("String variable to store the tex file contents in")]
        [ContentTypeConstraint(typeof(string))]
        [SerializeField] protected internal VariableReference _stringVariable = new VariableReference();

        public override void OnEnter()
        {
            base.OnEnter();
            if (_textFile != null && _stringVariable.Variable != null)
            {
                _stringVariable.SetValue(_textFile.text);
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_stringVariable.Variable == null)
            {
                return "Error: Variable not selected";
            }

            if (_textFile == null)
            {
                return "Error: Text file not selected";
            }

            return _stringVariable.VarKey;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, _stringVariable.Variable);
        }

        public override Color GetButtonColor()
        {
            return new Color32(253, 253, 150, 255);
        }
    }
}
