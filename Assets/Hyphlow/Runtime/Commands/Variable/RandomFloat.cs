using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Sets a float or double variable to a random value in the defined range.
    /// </summary>
    [Serializable]
    [CommandInfo("Variable",
                 "Random Float",
                 "Sets a float or double variable to a random value in the defined range.",
                 priority: 1)]
    public class RandomFloat : Hyphommand
    {
        [Tooltip("The variable that will get its value set. Can be a float or a double.")]
        [ContentTypeConstraint(typeof(float), typeof(double))]
        [SerializeField] protected internal VariableReference _variable = new VariableReference();

        [Tooltip("Minimum value for random range")]
        [SerializeField] protected internal FloatData _minValue = new FloatData();

        [Tooltip("Maximum value for random range")]
        [SerializeField] protected internal FloatData _maxValue = new FloatData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_minValue);
            _variableDataCache.Add(_maxValue);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_variable != null && _variable.Variable != null)
            {
                float val = UnityEngine.Random.Range(_minValue.Value, _maxValue.Value);
                _variable.SetValue(val);
            }
            Continue();
        }

        public override string GetSummary()
        {
            if (_variable == null || _variable.Variable == null)
            {
                return "Error: Variable not selected";
            }

            return $"Set {_variable.Variable.Key} between {_minValue.Value} and {_maxValue.Value}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_variable?.Variable, variable) ||
                ReferenceEquals(_minValue.VarRef, variable) ||
                ReferenceEquals(_maxValue.VarRef, variable);
        }

        public override Color GetButtonColor()
        {
            return new Color32(253, 253, 150, 255);
        }
    }
}
