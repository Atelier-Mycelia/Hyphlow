using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Add force to a Rigidbody2D
    /// </summary>
    [Serializable]
    [CommandInfo("Physics/Rigidbody2D",
                 "AddForce2D",
                 "Add force to a Rigidbody2D",
                 priority: 1)]
    public class AddForce2D : Hyphommand
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum ForceFunction
        {
            AddForce,
            AddForceAtPosition,
            AddRelativeForce
        }

        [SerializeField] protected internal RigidbodyTwoDData _rb = new RigidbodyTwoDData();

        [SerializeField] protected internal ForceMode2D _forceMode = ForceMode2D.Force;

        [SerializeField] protected internal ForceFunction _forceFunction = ForceFunction.AddForce;

        [Tooltip("Vector of force to be added")]
        [SerializeField] protected internal Vector2Data _force = new Vector2Data();

        [Tooltip("Scale factor to be applied to force as it is used.")]
        [SerializeField] protected internal FloatData _forceScaleFactor = new FloatData(1);

        [Tooltip("World position the force is being applied from. Used only in AddForceAtPosition")]
        [SerializeField] protected internal Vector2Data _atPosition = new Vector2Data();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_rb);
            _variableDataCache.Add(_force);
            _variableDataCache.Add(_forceScaleFactor);
            _variableDataCache.Add(_atPosition);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            Rigidbody2D body = _rb.Value;
            if (body == null)
            {
                Debug.LogError($"{LocationIdentifier}: No Rigidbody2D to add force to.");
                Continue();
                return;
            }

            Vector2 forceToApply = _force.Value * _forceScaleFactor.Value;
            switch (_forceFunction)
            {
                case ForceFunction.AddForce:
                    body.AddForce(forceToApply, _forceMode);
                    break;
                case ForceFunction.AddForceAtPosition:
                    body.AddForceAtPosition(forceToApply, _atPosition.Value, _forceMode);
                    break;
                case ForceFunction.AddRelativeForce:
                    body.AddRelativeForce(forceToApply, _forceMode);
                    break;
            }

            Continue();
        }

        public override string GetSummary()
        {
            return _forceMode + ": " + _force.Value;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Physics;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_rb.VarRef, variable) ||
                ReferenceEquals(_force.VarRef, variable) ||
                ReferenceEquals(_forceScaleFactor.VarRef, variable) ||
                ReferenceEquals(_atPosition.VarRef, variable) ||
                base.HasReference(variable);
        }
    }
}
