using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Convert Hyphlow Vector3 to Hyphlow Vector2
    /// </summary>
    [Serializable]
    [CommandInfo("Vector3",
                 "ToVector2",
                 "Convert Hyphlow Vector3 to Hyphlow Vector2",
                 priority: 1)]
    public class Vector3ToVector2 : Hyphommand
    {
        [ContentTypeConstraint(typeof(Vector3))]
        [SerializeField] protected internal VariableReference _vecThree = new VariableReference();

        [ContentTypeConstraint(typeof(Vector2))]
        [SerializeField] protected internal VariableReference _vecTwo = new VariableReference();

        public override void OnEnter()
        {
            base.OnEnter();
            if (_vecThree.Variable == null || _vecTwo.Variable == null)
            {
                _logMessage = $"{LocationIdentifier}: both the Vector3 and the Vector2 variable " +
                    "have to be selected.";
                Debug.LogWarning(_logMessage);
            }
            else
            {
                _vecTwo.SetValue(_vecThree.GetValue<Vector3>());
            }

            Continue();
        }

        public override string GetSummary()
        {
            bool variablesSet = _vecThree.Variable != null && _vecTwo.Variable != null;
            return variablesSet ?
                $"Converting {_vecThree.VarKey} to {_vecTwo.VarKey}" :
                "Error: variables not set";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, _vecThree.Variable) ||
                ReferenceEquals(variable, _vecTwo.Variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
