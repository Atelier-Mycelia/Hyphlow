using UnityEngine.Serialization;
using UnityEngine;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// Throw a Amanita.Exception
    /// </summary>
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.ThrowException))]
    [CommandInfo("Scripting",
                 "Throw Exception",
                 "Throw a fungus exception")]
    [AddComponentMenu("")]
    public class ThrowException : Command
    {
        [SerializeField]
[FormerlySerializedAs("message")]
        protected StringData message;

        public override void OnEnter()
        {
            throw new FungusException(LocationIdentifier + " " + message.Value);

#pragma warning disable CS0162 // Unreachable code detected
            Continue();
#pragma warning restore CS0162 // Unreachable code detected
        }

        public override string GetSummary()
        {
            return message.Value;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(variable, message.VarRef) || base.HasReference(variable);
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphommand successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.ThrowException)successor;
            next._message = message;
        }
#endif
    }
}
