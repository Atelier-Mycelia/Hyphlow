using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Loop over a fixed integer range, similar to a common for loop.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.LoopRange))]
    [CommandInfo("Flow",
                 "Loop Range",
                 "Loop over a fixed integer range, similar to a common for loop.", VisibleToUser = false)]
    [CommandInfo("Flow",
                 "For",
                 "Loop over a fixed integer range, similar to a common for loop.", VisibleToUser = false)]
    [AddComponentMenu("")]
[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class LoopRange : Condition
    {
        [Tooltip("Starting value for the counter variable")]
        [SerializeField]
[FormerlySerializedAs("startingValue")]
        protected IntegerData startingValue;

        [Tooltip("End value for the counter variable, exclusive")]
        [SerializeField]
[FormerlySerializedAs("endValue")]
        protected IntegerData endValue;

        [Tooltip("Optional int var to hold the current loop counter.")]
        [SerializeField]
[FormerlySerializedAs("counter")]
        protected IntegerData counter;

        [Tooltip("Step size for the counter, how much does it go up by each loop. Default 1")]
        [SerializeField]
[FormerlySerializedAs("step")]
        protected IntegerData step = new IntegerData(1);

        #region Public members

        public override bool IsLooping { get { return true; } }

        protected override void PreEvaluate()
        {
            //if we came from the end then we are already looping, if not this is first loop so prep
            if (ParentBlock.PreviousActiveCommandIndex != _endCommand.CommandIndex)
            {
                counter.Value = startingValue.Value;
            }
            else
            {
                counter.Value += (startingValue.Value <= endValue.Value ? step.Value : -step.Value);
            }
        }

        protected override bool EvaluateCondition()
        {
            return (startingValue.Value <= endValue.Value ?
                   counter.Value < endValue.Value :
                   counter.Value > endValue.Value);
        }

        protected override void OnFalse()
        {
            MoveToEnd();
        }

        protected override void OnValidate()
        {
            // no infinite loops
            if (step.Value == 0)
                step.Value = 1;

            //no negative steps, we do that automatically
            step.Value = Mathf.Abs(step.Value);
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(startingValue.integerRef, variable) || ReferenceEquals(endValue.integerRef, variable) ||
                ReferenceEquals(counter.integerRef, variable) || ReferenceEquals(step.integerRef, variable) ||
                base.HasReference(variable);
        }

        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.LoopRange)successor;
            next._startingValue = startingValue;
            next._endValue = endValue;
            next._counter = counter;
            next._step = step;
        }
#endif
    }
}
