using System;
using UnityEngine;
using GetSet = AtMycelia.Hyphlow.BaseVariableProperty.GetSet;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Get or Set the x,y,z fields of a vector3 via floatvars
    /// </summary>
    [Serializable]
    [CommandInfo("Vector3",
                 "Fields",
                 "Get or Set the x,y,z fields of a vector3 via floatvars",
                 priority: 1)]
    public class Vector3Fields : Hyphommand
    {
        [SerializeField] protected internal GetSet _getOrSet = GetSet.Get;

        [ContentTypeConstraint(typeof(Vector3), typeof(Vector2))]
        [SerializeField] protected internal VariableReference _vec3Var = new VariableReference();

        [SerializeField] protected internal FloatData _x = new FloatData();
        [SerializeField] protected internal FloatData _y = new FloatData();
        [SerializeField] protected internal FloatData _z = new FloatData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_x);
            _variableDataCache.Add(_y);
            _variableDataCache.Add(_z);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_vec3Var.Variable == null)
            {
                _logMessage = $"{LocationIdentifier}: no vector variable selected.";
                Debug.LogWarning(_logMessage);
                Continue();
                return;
            }

            if (_getOrSet == GetSet.Get)
            {
                var vector = _vec3Var.GetValue<Vector3>();
                _x.Value = vector.x;
                _y.Value = vector.y;
                _z.Value = vector.z;
            }
            else
            {
                _vec3Var.SetValue(new Vector3(_x.Value, _y.Value, _z.Value));
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_vec3Var.Variable == null)
            {
                return "Error: vec3 not set";
            }

            return $"{_getOrSet} ({_vec3Var.VarKey})";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_vec3Var.Variable, variable) ||
                ReferenceEquals(_x.VarRef, variable) ||
                ReferenceEquals(_y.VarRef, variable) ||
                ReferenceEquals(_z.VarRef, variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
