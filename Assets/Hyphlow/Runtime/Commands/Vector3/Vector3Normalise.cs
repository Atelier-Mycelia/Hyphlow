using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Normalise a vector3, output can be the same as the input
    /// </summary>
    [Serializable]
    [CommandInfo("Vector3",
                 "Normalise",
                 "Normalise a Vector3",
                 priority: 1)]
    public class Vector3Normalise : Hyphommand
    {
        [SerializeField] protected internal Vector3Data _vecThreeIn = new Vector3Data();

        [ContentTypeConstraint(typeof(Vector3))]
        [SerializeField] protected internal VariableReference _vecThreeOut = new VariableReference();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_vecThreeIn);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_vecThreeOut.Variable == null)
            {
                _logMessage = $"{LocationIdentifier}: no output variable selected.";
                Debug.LogWarning(_logMessage);
            }
            else
            {
                _vecThreeOut.SetValue(_vecThreeIn.Value.normalized);
            }

            Continue();
        }

        public override string GetSummary()
        {
            return _vecThreeOut.Variable == null ?
                "Needs output var" :
                _vecThreeOut.VarKey;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_vecThreeIn.VarRef, variable) ||
                ReferenceEquals(_vecThreeOut.Variable, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
