using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Add Torque to a Rigidbody2D
    /// </summary>
    [Serializable]
    [CommandInfo("Physics/Rigidbody2D",
                 "AddTorque2D",
                 "Add Torque to a Rigidbody2D",
                 priority: 1)]
    public class AddTorque2D : Hyphommand
    {
        [SerializeField] protected internal RigidbodyTwoDData _rb = new RigidbodyTwoDData();

        [SerializeField] protected internal ForceMode2D _forceMode = ForceMode2D.Force;

        [Tooltip("Amount of torque to be added")]
        [SerializeField] protected internal FloatData _force = new FloatData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_rb);
            _variableDataCache.Add(_force);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_rb.Value == null)
            {
                Debug.LogError($"{LocationIdentifier}: No Rigidbody2D to add torque to.");
            }
            else
            {
                _rb.Value.AddTorque(_force.Value, _forceMode);
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_rb.Value == null)
            {
                return "Error: rb not set";
            }

            string variable = _force.VarRef != null ? $" ({_force.VarRef.Key})" : "";
            return $"{_forceMode}: {_force.Value}{variable}";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Physics;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_rb.VarRef, variable) ||
                ReferenceEquals(_force.VarRef, variable) ||
                base.HasReference(variable);
        }
    }
}
