using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Linearly Interpolate from A to B
    /// </summary>
    [Serializable]
    [CommandInfo("Math",
                 "Lerp",
                 "Linearly Interpolate from A to B",
                 priority: 1)]
    public class Lerp : Hyphommand
    {
        public enum Mode
        {
            Lerp,
            LerpUnclamped,
            LerpAngle
        }

        [SerializeField] protected internal Mode _mode = Mode.Lerp;

        [SerializeField] protected internal FloatData _a = new FloatData(0);
        [SerializeField] protected internal FloatData _b = new FloatData(1);
        [SerializeField] protected internal FloatData _percentage = new FloatData();

        [Tooltip("Where the result of the function is stored.")]
        [SerializeField] protected internal FloatData _outValue = new FloatData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_a);
            _variableDataCache.Add(_b);
            _variableDataCache.Add(_percentage);
            _variableDataCache.Add(_outValue);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            switch (_mode)
            {
                case Mode.Lerp:
                    _outValue.Value = Mathf.Lerp(_a.Value, _b.Value, _percentage.Value);
                    break;
                case Mode.LerpUnclamped:
                    _outValue.Value = Mathf.LerpUnclamped(_a.Value, _b.Value, _percentage.Value);
                    break;
                case Mode.LerpAngle:
                    _outValue.Value = Mathf.LerpAngle(_a.Value, _b.Value, _percentage.Value);
                    break;
            }

            Continue();
        }

        public override string GetSummary()
        {
            return $"{_mode} [{_a.GetDescription()}-{_b.GetDescription()}]";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_a.VarRef, variable) ||
                ReferenceEquals(_b.VarRef, variable) ||
                ReferenceEquals(_percentage.VarRef, variable) ||
                ReferenceEquals(_outValue.VarRef, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
