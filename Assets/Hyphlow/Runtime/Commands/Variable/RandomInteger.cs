using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Sets a numeric variable to a random integer in the defined range.
    /// </summary>
    [Serializable]
    [CommandInfo("Variable",
                 "Random Integer",
                 "Sets a numeric variable to a random integer value in the defined range.",
                 priority: 1)]
    public class RandomInteger : Hyphommand
    {
        [Tooltip("The variable that will get its value set. Can be an integer, a float or a double.")]
        [ContentTypeConstraint(typeof(float), typeof(double), typeof(int))]
        [SerializeField] protected internal VariableReference _variable = new VariableReference();

        [Tooltip("Minimum value for random range")]
        [SerializeField] protected internal IntegerData _minValue = new IntegerData();

        [Tooltip("Maximum value for random range, exclusive")]
        [SerializeField] protected internal IntegerData _maxValue = new IntegerData();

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
                int valChosen = UnityEngine.Random.Range(_minValue.Value, _maxValue.Value);
                _variable.SetValue(valChosen);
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
