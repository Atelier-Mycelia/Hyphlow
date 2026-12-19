using System;
using UnityEngine;
using UnityEngine.Assertions;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Asserts on 2 variable values.
    /// </summary>
    [Serializable]
    [CommandInfo("Scripting",
                 "Assert",
                 "Assert based on compared values.",
                 priority: 1)]
    public class AssertCommand : Hyphommand
    {
        public enum Method
        {
            AreEqual,
            AreNotEqual,
        }

        [Tooltip("Shown by Unity if the assertion fails")]
        [SerializeField] protected internal StringData _message = new StringData("");

        [SerializeField] protected internal VariableReference _a = new VariableReference();
        [SerializeField] protected internal VariableReference _b = new VariableReference();
        [SerializeField] protected internal Method _method;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_message);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_a.Variable == null || _b.Variable == null)
            {
                Debug.LogError($"{LocationIdentifier}: Assert needs both variables set");
                Continue();
                return;
            }

            object first = _a.Variable.BoxedValue,
                second = _b.Variable.BoxedValue;
            string message = _message.Value;
            switch (_method)
            {
                case Method.AreEqual:
                    Assert.AreEqual(first, second, message);
                    break;
                case Method.AreNotEqual:
                    Assert.AreNotEqual(first, second, message);
                    break;
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (_a.Variable == null)
            {
                return "Error: No A variable";
            }

            if (_b.Variable == null)
            {
                return "Error: No B variable";
            }

            return $"{_a.VarKey} {_method} {_b.VarKey}";
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, _message.VarRef) ||
                ReferenceEquals(variable, _a.Variable) ||
                ReferenceEquals(variable, _b.Variable) ||
                base.HasReference(variable);
        }
    }
}
