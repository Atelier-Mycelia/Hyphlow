using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.StringToFloat))]
    [CommandInfo("Variable", 
        "StringToFloat",
        "Converts a string into a float", VisibleToUser = false)]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class StringToFloat : Command
    {
        [SerializeField] [FormerlySerializedAs("input")]
protected StringData input;
        [Tooltip("Where the float gets stored.")]
        [ContentTypeConstraint(typeof(float), typeof(double))]
        [SerializeField] protected VariableReference _output = new VariableReference();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(input);
        }


        public override void OnEnter()
        {
            base.OnEnter();

            float result;
            string stringToWorkWith = input.Value;
            if (_output.Variable == null)
            {
                Continue();
                return;
            }

            // Even InputFields that allow only numbers can have text that consists only of a period.
            if (stringToWorkWith == ".")
            {
                result = 0;
                _output.SetValue(result);
            }
            else
            {
                
                bool parseSuccess = float.TryParse(stringToWorkWith, out result);

                if (parseSuccess)
                {
                    _output.SetValue(result);
                }
                else
                {
                    string format = "StringToFloat Command in Block {0} of {1}'s Flowchart: input does not have a valid string to convert to a float.";
                    string errorMessage = string.Format(format, this.ParentBlock.BlockName,
                        this.gameObject.name);
                    Debug.LogError(errorMessage);
                }
            }

            Continue();
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_output.Variable, variable) ||
                ReferenceEquals(input.VarRef, variable);
        }

        #region Backwards Compatibility
        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            if (Variable.CanBeLinkedTo(_oldOutput))
            {
                _output.Variable = _oldOutput;
                _oldOutput = null;
            }
        }

        [SerializeField, HideInInspector]
        [FormerlySerializedAs("output")]
        protected FloatVariable _oldOutput;
        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.StringToFloat)successor;
            next._input = input;
            next._output = _output;
        }
#endif
    }
}
