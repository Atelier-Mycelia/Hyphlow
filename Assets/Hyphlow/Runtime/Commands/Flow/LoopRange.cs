using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Loop over a fixed integer range, similar to a common for loop.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Loop Range",
                 "Loop over a fixed integer range, similar to a common for loop.",
                 priority: 1)]
    [CommandInfo("Flow",
                 "For",
                 "Loop over a fixed integer range, similar to a common for loop.",
                 priority: 1)]
    public class LoopRange : ConditionHyphommand
    {
        [Tooltip("Starting value for the counter variable")]
        [SerializeField] protected internal IntegerData _startingValue = new IntegerData();

        [Tooltip("End value for the counter variable, exclusive")]
        [SerializeField] protected internal IntegerData _endValue = new IntegerData();

        [Tooltip("Optional int var to hold the current loop counter.")]
        [SerializeField] protected internal IntegerData _counter = new IntegerData();

        [Tooltip("Step size for the counter, how much does it go up by each loop. Default 1")]
        [SerializeField] protected internal IntegerData _step = new IntegerData(1);

        public override bool IsLooping => true;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_startingValue);
            _variableDataCache.Add(_endValue);
            _variableDataCache.Add(_counter);
            _variableDataCache.Add(_step);
        }

        protected override void PreEvaluate()
        {
            // Coming from the End means we're already looping, else this is the first pass
            if (ParentBlock.PreviousActiveCommandIndex != _endCommand.CommandIndex)
            {
                _counter.Value = _startingValue.Value;
                return;
            }

            _counter.Value += CountsUp ? StepSize : -StepSize;
        }

        private bool CountsUp => _startingValue.Value <= _endValue.Value;

        // A step of 0 would loop forever, and the direction comes from the range, not the sign
        private int StepSize => Mathf.Max(1, Mathf.Abs(_step.Value));

        protected override bool EvaluateCondition()
        {
            return CountsUp ?
                _counter.Value < _endValue.Value :
                _counter.Value > _endValue.Value;
        }

        protected override void OnFalse()
        {
            MoveToEnd();
        }

        public override string GetSummary()
        {
            return $"{_startingValue.Value} to {_endValue.Value}, step {StepSize}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_startingValue.VarRef, variable) ||
                ReferenceEquals(_endValue.VarRef, variable) ||
                ReferenceEquals(_counter.VarRef, variable) ||
                ReferenceEquals(_step.VarRef, variable);
        }
    }
}
