using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Map a value that exists in 1 range of numbers to another.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Map))]
    [CommandInfo("Math",
                 "Map",
                 "Map a value that exists in 1 range of numbers to another.", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Map : Command
    {
        //[Tooltip("LHS Value ")]
        [SerializeField]
[FormerlySerializedAs("initialRangeLower")]
[FormerlySerializedAs("initialRangeUpper")]
[FormerlySerializedAs("value")]
        protected FloatData initialRangeLower = new FloatData(0), initialRangeUpper = new FloatData(1), value;
        
        [SerializeField]
[FormerlySerializedAs("newRangeLower")]
[FormerlySerializedAs("newRangeUpper")]
        protected FloatData newRangeLower = new FloatData(0), newRangeUpper = new FloatData(1);
        
        [SerializeField]
[FormerlySerializedAs("outValue")]
        protected FloatData outValue;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(initialRangeLower);
            _variableDataCache.Add(initialRangeUpper);
            _variableDataCache.Add(value);
            _variableDataCache.Add(newRangeLower);
            _variableDataCache.Add(newRangeUpper);
            _variableDataCache.Add(outValue);
        }

        public override void OnEnter()
        {
            var p = value.Value - initialRangeLower.Value;
            p /= initialRangeUpper.Value - initialRangeLower.Value;

            var res = p * (newRangeUpper.Value - newRangeLower.Value);
            res += newRangeLower.Value;

            outValue.Value = res;

            Continue();
        }

        public override string GetSummary()
        {
            return "Map [" + initialRangeLower.Value.ToString() + "-" + initialRangeUpper.Value.ToString() + "] to [" +
                newRangeLower.Value.ToString() + "-" + newRangeUpper.Value.ToString() + "]";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(initialRangeLower.VarRef, variable) || 
                ReferenceEquals(initialRangeUpper.VarRef, variable) || 
                ReferenceEquals(value.VarRef, variable) ||
                   ReferenceEquals(newRangeLower.VarRef, variable) || 
                   ReferenceEquals(newRangeUpper.VarRef, variable) ||
                   ReferenceEquals(outValue.VarRef, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Map)successor;
            next._initialRangeLower = initialRangeLower;
            next._initialRangeUpper = initialRangeUpper;
            next._value = value;
            next._newRangeLower = newRangeLower;
            next._newRangeUpper = newRangeUpper;
            next._outValue = outValue;
        }
#endif
    }
}
