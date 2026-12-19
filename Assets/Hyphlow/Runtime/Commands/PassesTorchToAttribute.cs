using System;
using System.Diagnostics;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Marks a legacy Command or event handler that Hyphration can replace with a Hyphommand or
    /// Hyphandler, and says which one. Only the class that carries it counts: a user's subclass
    /// of it doesn't inherit it, as the successor may not do what the subclass does.
    ///
    /// Editor-only, like the conversion it drives (see <see cref="ICommandTorchPasser"/> and
    /// <see cref="IHandlerTorchPasser"/>); it's left out of player builds.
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

    /// <summary>
    /// What Hyphration needs from a legacy Command to replace it with its successor. The members
    /// only exist in the editor.
    /// </summary>
    public interface ICommandTorchPasser
    {
#if UNITY_EDITOR
        bool HasTorchToPass { get; }
        void UpgradeLegacyData();
        Hyphommand PassTheTorch();
#endif
    }

    /// <summary>
    /// The event handler counterpart of <see cref="ICommandTorchPasser"/>.
    /// </summary>
    public interface IHandlerTorchPasser
    {
#if UNITY_EDITOR
        bool HasTorchToPass { get; }
        void UpgradeLegacyData();
        Hyphandler PassTheTorch();
#endif
    }
}
