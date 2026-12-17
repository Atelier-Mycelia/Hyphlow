using UnityEngine;

using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Vector3 add, sub, mul, div arithmetic
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Vector3Arithmetic))]
    [CommandInfo("Vector3",
                 "Arithmetic",
                 "Vector3 add, sub, mul, div arithmetic", VisibleToUser = false)]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Vector3Arithmetic : Command
    {
        [SerializeField]
        [FormerlySerializedAs("lhs")]
        protected Vector3Data _lhs;
        [SerializeField]
        [FormerlySerializedAs("rhs")]
        protected Vector3Data _rhs;
        [SerializeField]
        [ContentTypeConstraint(typeof(Vector3))]
        protected VariableReference _outputVar;

        public enum Operation
        {
            Add,
            Sub,
            Mul,
            Div
        }

        [SerializeField]
        [FormerlySerializedAs("operation")]
        protected Operation _operation = Operation.Add;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_lhs);
            _variableDataCache.Add(_rhs);
        }

        public override void OnEnter()
        {
            Vector3 valToSet;
            switch (_operation)
            {
                case Operation.Add:
                    valToSet = _lhs.Value + _rhs.Value;
                    _outputVar.SetValue(valToSet);
                    break;
                case Operation.Sub:
                    valToSet = _lhs.Value - _rhs.Value;
                    _outputVar.SetValue(valToSet);
                    break;
                case Operation.Mul:
                    valToSet = _lhs.Value;
                    valToSet.Scale(_rhs.Value);
                    _outputVar.SetValue(valToSet);
                    break;
                case Operation.Div:
                    valToSet = _lhs.Value;
                    valToSet.Scale(new Vector3(1.0f / _rhs.Value.x,
                        1.0f / _rhs.Value.y,
                        1.0f / _rhs.Value.z));
                    _outputVar.SetValue(valToSet);
                    break;
                default:
                    break;
            }
            Continue();
        }

        public override string GetSummary()
        {
            if (_outputVar.Variable == null)
            {
                return "Error: no output set";
            }

            string result = $"{_operation} {GetSummaryString(_lhs)} and {GetSummaryString(_rhs)}, " +
                $"put into {_outputVar.Variable.Key}";
            return result;
        }

        private static string GetSummaryString(Vector3Data var3Data)
        {
            return var3Data.VarRef != null ? 
                var3Data.VarRef.Key : 
                var3Data.Value.ToString();
        }
        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            if (ReferenceEquals(_lhs.VarRef, variable) || 
                ReferenceEquals(_rhs.VarRef, variable) || 
                ReferenceEquals(_outputVar.Variable, variable))
                return true;

            return false;
        }

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            output?.CarryLegacyData();
            if (output != null && !output.HasWaitingLegacyLink)
            {
                if (output.RepresentingVar)
                {
                    _outputVar.Variable = output.VarRef;
                }
                output = null;
            }
        }

        [SerializeField]
        [HideInInspector]
[FormerlySerializedAs("output")]
        protected Vector3Data output;

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Vector3Arithmetic)successor;
            next._lhs = _lhs;
            next._rhs = _rhs;
            next._outputVar = _outputVar;
            next._operation = (AtMycelia.Hyphlow.Vector3Arithmetic.Operation)(int)_operation;
        }
#endif
    }
}
