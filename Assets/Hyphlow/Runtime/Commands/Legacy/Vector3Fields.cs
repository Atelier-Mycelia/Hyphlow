using UnityEngine;

using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Get or Set the x,y,z fields of a vector3 via floatvars
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.Vector3Fields))]
    [CommandInfo("Vector3",
                 "Fields",
                 "Get or Set the x,y,z fields of a vector3 via floatvars", VisibleToUser = false)]
    [AddComponentMenu("")]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class Vector3Fields : Command
    {
        public enum GetSet
        {
            Get,
            Set,
        }

        [SerializeField]
        [FormerlySerializedAs("getOrSet")]
        private GetSet _getOrSet = GetSet.Get;

        public GetSet GetOrSet
        {
            get => _getOrSet;
            set => _getOrSet = value;
        }

        [SerializeField]
        [ContentTypeConstraint(typeof(Vector3), typeof(Vector2))]
        protected VariableReference _vec3Var;

        [SerializeField]
        [FormerlySerializedAs("x")]
        protected FloatData _x;

        [SerializeField]
        [FormerlySerializedAs("y")]
        protected FloatData _y;

        [SerializeField]
        [FormerlySerializedAs("z")]
        protected FloatData _z;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_x);
            _variableDataCache.Add(_y);
            _variableDataCache.Add(_z);
        }

        public override void OnEnter()
        {
            switch (_getOrSet)
            {
                case GetSet.Get:

                    var v = _vec3Var.GetValue<Vector3>();

                    _x.Value = v.x;
                    _y.Value = v.y;
                    _z.Value = v.z;
                    break;
                case GetSet.Set:
                    Vector3 newVal = new Vector3(_x.Value, _y.Value, _z.Value);
                    Debug.Log($"Setting vector3 to {newVal}");
                    _vec3Var.SetValue(newVal);
                    break;
                default:
                    break;
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_vec3Var.Variable == null)
            {
                return "Error: vec3 not set";
            }

            return _getOrSet.ToString() + " (" + _vec3Var.Variable.Key + ")";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            if (ReferenceEquals(_vec3Var.Variable, variable) || 
                ReferenceEquals(_x.VarRef, variable) || 
                ReferenceEquals(_y.VarRef, variable) || 
                ReferenceEquals(_z.VarRef, variable))
                return true;

            return false;
        }

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            _vec3?.CarryLegacyData();
            if (_vec3 != null && !_vec3.HasWaitingLegacyLink)
            {
                if (_vec3.RepresentingVar)
                {
                    _vec3Var.Variable = _vec3.VarRef;
                }

                _vec3 = null;
            }
        }

        [SerializeField]
        [FormerlySerializedAs("vec3")]
        [HideInInspector]
        protected Vector3Data _vec3;

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.Vector3Fields)successor;
            next._vec3Var = _vec3Var;
            next._x = _x;
            next._y = _y;
            next._z = _z;
            next._getOrSet = (AtMycelia.Hyphlow.BaseVariableProperty.GetSet)(int)_getOrSet;
        }
#endif
    }
}
