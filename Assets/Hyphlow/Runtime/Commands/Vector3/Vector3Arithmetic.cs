using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Vector3 add, sub, mul, div arithmetic
    /// </summary>
    [Serializable]
    [CommandInfo("Vector3",
                 "Arithmetic",
                 "Vector3 add, sub, mul, div arithmetic",
                 priority: 1)]
    public class Vector3Arithmetic : Hyphommand
    {
        public enum Operation
        {
            Add,
            Sub,
            Mul,
            Div
        }

        [SerializeField] protected internal Vector3Data _lhs = new Vector3Data();
        [SerializeField] protected internal Vector3Data _rhs = new Vector3Data();

        [ContentTypeConstraint(typeof(Vector3))]
        [SerializeField] protected internal VariableReference _outputVar = new VariableReference();

        [SerializeField] protected internal Operation _operation = Operation.Add;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_lhs);
            _variableDataCache.Add(_rhs);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_outputVar.Variable == null)
            {
                _logMessage = $"{LocationIdentifier}: no output variable selected.";
                Debug.LogWarning(_logMessage);
                Continue();
                return;
            }

            _outputVar.SetValue(Calculate(_lhs.Value, _rhs.Value));
            Continue();
        }

        private Vector3 Calculate(Vector3 lhs, Vector3 rhs)
        {
            switch (_operation)
            {
                case Operation.Sub:
                    return lhs - rhs;
                case Operation.Mul:
                    return Vector3.Scale(lhs, rhs);
                case Operation.Div:
                    return new Vector3(lhs.x / rhs.x, lhs.y / rhs.y, lhs.z / rhs.z);
                default:
                    return lhs + rhs;
            }
        }

        public override string GetSummary()
        {
            if (_outputVar.Variable == null)
            {
                return "Error: no output set";
            }

            return $"{_operation} {_lhs.GetDescription()} and {_rhs.GetDescription()}, " +
                $"put into {_outputVar.VarKey}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_lhs.VarRef, variable) ||
                ReferenceEquals(_rhs.VarRef, variable) ||
                ReferenceEquals(_outputVar.Variable, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
