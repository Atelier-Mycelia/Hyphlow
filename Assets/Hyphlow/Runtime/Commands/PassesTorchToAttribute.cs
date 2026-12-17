using System;
using System.Diagnostics;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Marks a legacy Command that Hyphration can replace with a Hyphommand, and says which one.
    /// Only the class that carries it counts: a user's subclass of it doesn't inherit it, as the
    /// successor may not do what the subclass does.
    ///
    /// Editor-only, like the conversion it drives (see <see cref="Command.PassTheTorch"/>); it's
    /// left out of player builds.
    /// </summary>
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class PassesTorchToAttribute : Attribute
    {
        public PassesTorchToAttribute(Type successor)
        {
            Successor = successor;
        }

        public Type Successor { get; }
    }
}
