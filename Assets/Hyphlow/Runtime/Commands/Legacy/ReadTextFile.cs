using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Reads in a text file and stores the contents in a string variable.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.ReadTextFile))]
    [CommandInfo("Variable",
                 "Read Text File",
                 "Reads in a text file and stores the contents in a string variable", VisibleToUser = false)]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class ReadTextFile : Command
    {
        [Tooltip("Text file to read into the string variable")]
        [SerializeField] [FormerlySerializedAs("textFile")]
protected TextAsset textFile;

        [Tooltip("String variable to store the tex file contents in")]
        [ContentTypeConstraint(typeof(string))]
        [SerializeField] protected VariableReference _stringVariable = new VariableReference();

        #region Public members

        public override void OnEnter() 
        {
            if (textFile == null || 
                _stringVariable.Variable == null) 
            {
                Continue();
                return;
            }

            _stringVariable.SetValue(textFile.text);

            Continue();
        }

        public override string GetSummary()
        {
            if (_stringVariable.Variable == null)
            {
                return "Error: Variable not selected";
            }

            if (textFile == null)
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

        #endregion

        #region Backwards Compatibility
        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (Variable.CanBeLinkedTo(_oldStringVariable))
            {
                _stringVariable.Variable = _oldStringVariable;
                _oldStringVariable = null;
            }
        }

        [SerializeField, HideInInspector]
        [FormerlySerializedAs("stringVariable")]
        protected StringVariable _oldStringVariable;
        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.ReadTextFile)successor;
            next._textFile = textFile;
            next._stringVariable = _stringVariable;
        }
#endif
    }
}
