using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Sets a game object in the scene to be active / inactive.
    /// </summary>
    [Serializable]
    [CommandInfo("Scripting",
                 "Set Active",
                 "Sets a game object in the scene to be active / inactive.",
                 priority: 1)]
    public class SetActive : Hyphommand
    {
        [Tooltip("Reference to game object to enable / disable")]
        [SerializeField] protected internal GameObjectData _targetGameObject = new GameObjectData();

        [Tooltip("Set to true to enable the game object")]
        [SerializeField] protected internal BooleanData _activeState = new BooleanData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_targetGameObject);
            _variableDataCache.Add(_activeState);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            GameObject target = _targetGameObject.Value;
            if (target != null)
            {
                target.SetActive(_activeState.Value);
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_targetGameObject.Value == null && !_targetGameObject.RepresentingVar)
            {
                return "Error: No game object selected";
            }

            string targetName = _targetGameObject.RepresentingVar ?
                _targetGameObject.VarRef.Key :
                _targetGameObject.Value.name;
            return $"{targetName} = {_activeState.GetDescription()}";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_targetGameObject.VarRef, variable) ||
                ReferenceEquals(_activeState.VarRef, variable) ||
                base.HasReference(variable);
        }
    }
}
