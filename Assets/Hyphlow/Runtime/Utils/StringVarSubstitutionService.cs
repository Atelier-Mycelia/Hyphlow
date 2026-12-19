using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Service for substituting Hyphlow IVariable values in strings.
    /// </summary>
    public class StringVarSubstitutionService : IStringVarSubstitutor
    {
        /// <summary>
        /// Shared default instance for callers that don't need custom configuration.
        /// </summary>
        public static IStringVarSubstitutor Shared { get; } = new StringVarSubstitutionService();

        public const string SubstituteVariableRegexString = "{\\$.*?}";

        public string SubstituteVariables(string input, IVariableSource variableSource)
        {
            if (string.IsNullOrEmpty(input))
            {
                return input;
            }

            if (variableSource == null)
            {
                string errorMessage = "StringVarSubstitutionService.SubstituteVariables was called with " +
                    "a null IVariableSource. Returning the input string without substitution.";
                Debug.LogError(errorMessage);
                return input;
            }

            Regex regex = new Regex(SubstituteVariableRegexString);
            MatchCollection matches = regex.Matches(input);
            if (matches.Count == 0)
            {
                return input;
            }

            StringBuilder sb = new StringBuilder(input);
            HashSet<string> missingKeys = null;
            bool changed = false;

            for (int i = 0; i < matches.Count; i++)
            {
                Match match = matches[i];
                string key = match.Value.Substring(2, match.Value.Length - 3);
                if (TryGetVariableValue(key, variableSource, out string value))
                {
                    sb.Replace(match.Value, value);
                    changed = true;
                    continue;
                }

                missingKeys ??= new HashSet<string>(StringComparer.Ordinal);
                if (missingKeys.Add(key))
                {
                    Debug.LogError($"StringVarSubstitutionService: Variable key '{key}' was not found in any Flowchart or global variable sets.");
                }
            }

            return changed ? sb.ToString() : input;
        }

        private bool TryGetVariableValue(string key, IVariableSource variableSource, out string value)
        {
            IVariable variable;
            if (TryGetVarFromSource(variableSource, key, out variable) ||
                TryGetVarFromScene(variableSource, key, out variable) ||
                TryGetVarFromGlobalSources(key, out variable))
            {
                value = variable.BoxedValue.ToString();
                return true;
            }

            value = null;
            return false;
        }

        private bool TryGetVarFromSource(IVariableSource source, string key, out IVariable variable)
        {
            variable = source.GetVariable(key, StringComparison.Ordinal);
            return variable != null;
        }

        private bool TryGetVarFromScene(IVariableSource sourceToIgnore, string key, 
            out IVariable variable)
        {
            variable = null;
            Flowchart winner = null;
            IReadOnlyList<Flowchart> flowcharts = FlowchartRegistry.GetSceneFlowcharts();
            for (int i = 0; i < flowcharts.Count; i++)
            {
                Flowchart flowchart = flowcharts[i];
                if (flowchart == null || ReferenceEquals(flowchart, sourceToIgnore))
                {
                    continue;
                }

                IVariable candidate = flowchart.GetVariable(key, StringComparison.Ordinal);
                bool isVisibleToUs = candidate != null &&
                    AccessScopeDefaults.IsVisibleToOutsiders(candidate.Scope);
                if (!isVisibleToUs)
                {
                    continue;
                }

                if (winner != null)
                {
                    WarnAboutAmbiguousKey(key, winner, flowchart);
                    break;
                }

                variable = candidate;
                winner = flowchart;
            }

            bool result = variable != null;
            return result;
        }

        // Which Flowchart is first depends on the registry's order, which nobody controls, so
        // the author needs to hear about it. Once per key, since this runs on every substitution.
        private void WarnAboutAmbiguousKey(string key, Flowchart winner, Flowchart runnerUp)
        {
            if (!_warnedAmbiguousKeys.Add(key))
            {
                return;
            }

            Debug.LogWarning($"StringVarSubstitutionService: '{key}' is visible in more than one " +
                $"other Flowchart ({winner.name} and {runnerUp.name}), so {{${key}}} uses the one " +
                $"in {winner.name}. Give them different keys, or make the one you mean local.",
                winner);
        }

        private readonly HashSet<string> _warnedAmbiguousKeys = new HashSet<string>(StringComparer.Ordinal);

        private bool TryGetVarFromGlobalSources(string key, out IVariable variable)
        {
            variable = null;
            var sourcesToConsider = VariableRegistry.RegisteredSources;
            for (int i = 0; i < sourcesToConsider.Count; i++)
            {
                VariableSet source = sourcesToConsider[i];
                if (source == null)
                {
                    continue;
                }

                IVariable candidate = source.GetVariableByName(key, StringComparison.Ordinal);
                if (candidate != null)
                {
                    variable = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Finds all variables in the input string that match the format {$VarName} and
        /// adds them to the provided list.
        /// </summary>
        public virtual void DetermineSubstitutionVariables(string str, IVariableSource varSource,
            IList<IVariable> vars)
        {
            // Match the regular expression pattern against a text string.
            var results = _subVarRegex.Matches(str);
            for (int i = 0; i < results.Count; i++)
            {
                var match = results[i];
                string varName = match.Value.Substring(2, match.Value.Length - 3);
                var elem = varSource.GetVariable(varName);
                if (elem != null)
                {
                    vars.Add(elem);
                }
            }
        }

        private static readonly Regex _subVarRegex = new Regex(SubstituteVariableRegexString);

    }
}