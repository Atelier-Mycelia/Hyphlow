using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Stop velocity and angular velocity on a Rigidbody2D
    /// </summary>
    [Serializable]
    [CommandInfo("Physics/Rigidbody2D",
                 "StopMotion2D",
                 "Stop velocity and angular velocity on a Rigidbody2D",
                 priority: 1)]
    public class StopMotionRigidBody2D : Hyphommand
    {
        // Serialized by value, in Fungus's order. Only append.
        public enum Motion
        {
            Velocity,
            AngularVelocity,
            AngularAndLinearVelocity
        }

        [SerializeField] protected internal RigidbodyTwoDData _rb = new RigidbodyTwoDData();

        [SerializeField] protected internal Motion _motionToStop = Motion.AngularAndLinearVelocity;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_rb);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            Rigidbody2D body = _rb.Value;
            if (body == null)
            {
                Debug.LogError($"{LocationIdentifier}: No Rigidbody2D to stop.");
                Continue();
                return;
            }

            if (_motionToStop != Motion.AngularVelocity)
            {
#if UNITY_6000_0_OR_NEWER
                body.linearVelocity = Vector2.zero;
#else
                body.velocity = Vector2.zero;
#endif
            }

            if (_motionToStop != Motion.Velocity)
            {
                body.angularVelocity = 0;
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_rb.VarRef != null)
            {
                return $"{_motionToStop} on {_rb.VarRef.Key}";
            }

            return _rb.Value != null ?
                $"{_motionToStop} on {_rb.Value.name}" :
                "Error: No Rigidbody2D referenced";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Physics;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_rb.VarRef, variable) || base.HasReference(variable);
        }
    }
}
