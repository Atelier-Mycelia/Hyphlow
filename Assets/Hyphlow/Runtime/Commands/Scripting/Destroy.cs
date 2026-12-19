using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Destroys a specified game object in the scene.
    /// </summary>
    [Serializable]
    [CommandInfo("Scripting",
                 "Destroy",
                 "Destroys a specified game object in the scene.",
                 priority: 1)]
    public class Destroy : Hyphommand
    {
        [Tooltip("Reference to game object to destroy")]
        [SerializeField] protected internal GameObjectData _targetGameObject = new GameObjectData();

        [Tooltip("Optional delay given to destroy")]
        [SerializeField] protected internal FloatData _destroyInXSeconds = new FloatData(0);

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_targetGameObject);
            _variableDataCache.Add(_destroyInXSeconds);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            GameObject target = _targetGameObject.Value;
            if (target != null)
            {
                UnityEngine.Object.Destroy(target, _destroyInXSeconds.Value);
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_targetGameObject.Value == null && !_targetGameObject.RepresentingVar)
            {
                return "Error: No game object selected";
            }

            string result = _targetGameObject.RepresentingVar ?
                _targetGameObject.VarRef.Key :
                _targetGameObject.Value.name;
            if (_destroyInXSeconds.Value != 0)
            {
                result += $" in {_destroyInXSeconds.Value} seconds";
            }

            return result;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_targetGameObject.VarRef, variable) ||
                ReferenceEquals(_destroyInXSeconds.VarRef, variable) ||
                base.HasReference(variable);
        }
    }
}
