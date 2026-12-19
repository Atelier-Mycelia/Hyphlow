using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// What the Math Hyphommands that turn one float into another share. Subclasses only say
    /// how to calculate. Successor to <see cref="BaseUnaryMathCommand"/>.
    /// </summary>
    [Serializable]
    public abstract class UnaryMathHyphommand : Hyphommand
    {
        [Tooltip("Value to be passed in to the function.")]
        [SerializeField] protected internal FloatData _inValue = new FloatData();

        [Tooltip("Where the result of the function is stored.")]
        [SerializeField] protected internal FloatData _outValue = new FloatData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_inValue);
            _variableDataCache.Add(_outValue);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            _outValue.Value = Calculate(_inValue.Value);
            Continue();
        }

        protected abstract float Calculate(float value);

        public override string GetSummary()
        {
            return $"in: {_inValue.GetDescription()}, out: {_outValue.GetDescription()}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, _inValue.VarRef) ||
                ReferenceEquals(variable, _outValue.VarRef);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
