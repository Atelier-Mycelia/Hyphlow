using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Calls DontDestroyOnLoad on the target gameobject.
    /// </summary>
    [Serializable]
    [CommandInfo("Scripting",
                 "DestroyOnLoad",
                 "Calls DontDestroyOnLoad on the target gameobject",
                 priority: 1)]
    public class DestroyOnLoad : Hyphommand
    {
        [SerializeField] protected internal GameObjectData _target = new GameObjectData();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_target);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            GameObject target = _target.Value;
            if (target != null)
            {
                UnityEngine.Object.DontDestroyOnLoad(target);
            }
            else
            {
                Debug.LogWarning($"{LocationIdentifier}: no target set");
            }

            Continue();
        }

        public override string GetSummary()
        {
            return _target.Value != null ? _target.Value.name : "Error: no target set";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, _target.VarRef) || base.HasReference(variable);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
