using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Assertions;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Assert on 2 Amanita variable values.
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.AssertCommand))]
    [CommandInfo("Scripting",
                 "Assert",
                 "Assert based on compared values.")]
    [AddComponentMenu("")]
    [MovedFrom("AtMycelia.Mycorrhiza.Commands")]
    public class AssertCommand : Command
    {
        [SerializeField]
        [FormerlySerializedAs("message")]
        protected StringData message;

        [SerializeField]
        [VariableProperty()]
        [FormerlySerializedAs("a")]
        [FormerlySerializedAs("b")]
        protected Variable a, b;

        public enum Method
        {
            AreEqual,
            AreNotEqual,
        }

        [SerializeField]
[FormerlySerializedAs("method")]
        protected Method method;

        public override void OnEnter()
        {
            switch (method)
            {
                case Method.AreEqual:
                    Assert.AreEqual(a.GetValue(), b.GetValue());
                    break;

                case Method.AreNotEqual:
                    Assert.AreNotEqual(a.GetValue(), b.GetValue());
                    break;

                default:
                break;
            }

            Continue();
        }

        public override string GetSummary()
        {
            if (a == null)
                return "Error: No A variable";
            if (b == null)
                return "Error: No B variable";

            return a.Key + " " + method.ToString() + " " + b.Key;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, message.VarRef) ||
                ReferenceEquals(variable, a) || ReferenceEquals(variable, b) ||
                base.HasReference(variable);
        }

        [SerializeField, HideInInspector] protected VariableReference _aRef = new VariableReference();
        [SerializeField, HideInInspector] protected VariableReference _bRef = new VariableReference();

        public override void UpgradeLegacyData()
        {
            base.UpgradeLegacyData();
            LinkIfEmpty(_aRef, a);
            LinkIfEmpty(_bRef, b);
        }

        private static void LinkIfEmpty(VariableReference reference, Variable old)
        {
            if (reference.Variable == null && Variable.CanBeLinkedTo(old))
            {
                reference.Variable = old;
            }
        }


#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.AssertCommand)successor;
            next._message = message;
            next._a = _aRef;
            next._b = _bRef;
            next._method = (AtMycelia.Hyphlow.AssertCommand.Method)(int)method;
        }
#endif
    }
}