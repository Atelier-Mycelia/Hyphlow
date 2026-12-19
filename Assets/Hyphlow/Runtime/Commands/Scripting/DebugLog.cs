using System;
using System.Collections.Generic;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Type of log message. Maps directly to Unity's log types.
    /// </summary>
    public enum DebugLogType
    {
        /// <summary> Informative log message. </summary>
        Info,
        /// <summary> Warning log message. </summary>
        Warning,
        /// <summary> Error log message. </summary>
        Error
    }

    /// <summary>
    /// Writes a log message to the debug console.
    /// </summary>
    [Serializable]
    [CommandInfo("Scripting",
                 "Debug Log",
                 "Writes a log message to the debug console.",
                 priority: 1)]
    public class DebugLog : Hyphommand
    {
        [Tooltip("Display type of debug log info")]
        [SerializeField] protected internal DebugLogType _logType;

        [Tooltip("Text to write to the debug log. Supports variable substitution, e.g. {$Myvar}")]
        [SerializeField] protected internal StringDataMulti _logMessage = new StringDataMulti();

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_logMessage);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            string message = _logMessage.Value;
            Flowchart flowchart = GetFlowchart();
            if (flowchart != null)
            {
                message = StringVarSubstitutionService.Shared.SubstituteVariables(message, flowchart);
            }

            switch (_logType)
            {
                case DebugLogType.Info:
                    Debug.Log(message);
                    break;
                case DebugLogType.Warning:
                    Debug.LogWarning(message);
                    break;
                case DebugLogType.Error:
                    Debug.LogError(message);
                    break;
            }

            Continue();
        }

        public override string GetSummary()
        {
            return _logMessage.GetDescription();
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_logMessage.VarRef, variable) ||
                IsSubstituted(variable) ||
                base.HasReference(variable);
        }

        private bool IsSubstituted(IVariable variable)
        {
            Flowchart flowchart = GetFlowchart();
            if (flowchart == null)
            {
                return false;
            }

            var substituted = new List<IVariable>();
            StringVarSubstitutionService.Shared.DetermineSubstitutionVariables(
                _logMessage.Value, flowchart, substituted);
            return substituted.Contains(variable);
        }
    }
}
