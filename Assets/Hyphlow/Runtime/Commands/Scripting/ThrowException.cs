using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow
{
    [Serializable]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public class FungusException : Exception
    {
        public FungusException()
        {
        }

        public FungusException(string message) : base(message)
        {
        }

        public FungusException(string message, Exception inner) : base(message, inner)
        {
        }

        protected FungusException(
            System.Runtime.Serialization.SerializationInfo info,
            System.Runtime.Serialization.StreamingContext context) : base(info, context) { }
    }

    /// <summary>
    /// Throws a <see cref="FungusException"/>.
    /// </summary>
    [Serializable]
    [CommandInfo("Scripting",
                 "Throw Exception",
                 "Throw a fungus exception",
                 priority: 1)]
    public class ThrowException : Hyphommand
    {
        [SerializeField] protected internal StringData _message = new StringData("");

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_message);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            throw new FungusException(LocationIdentifier + " " + _message.Value);
        }

        public override string GetSummary()
        {
            return _message.Value;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, _message.VarRef) || base.HasReference(variable);
        }
    }
}
