using System;
using System.Collections.Generic;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Runtime-agnostic contract for command-like instruction units.
    /// Intended for both MonoBehaviour Commands and future POCO Commands.
    /// </summary>
    public interface ICommand : IHasItemId<byte>, IRefreshable, IHasName
    {
        string LocationIdentifier { get; }
        /// <summary>
        /// Whether or not this command should be skipped during execution. This is good for when
        /// you have stuff like the Comment and Label Commands that aren't meant to wrap logic,
        /// but just exist to provide metadata or context for other Commands. 
        /// </summary>
        bool SkipExecution { get; }
        bool NonStandardPaste { get; }
        void GetConnectedBlocks(ref IList<IBlock> toPopulate);
        bool Enabled { get; set; }
        void OnCommandAdded(IBlock parentBlock);
        void OnCommandRemoved(IBlock parentBlock);
        IBlock ParentBlock { get; set; }
        string ErrorMessage { get; }

        event Action<ICommand> ExecStarted;
        event Action<ICommand> ExecEnded;
        sbyte CommandIndex { get; set; }

        bool IsExecuting { get; set; }
        float ExecutionIconTimer { get; set; }

        /// <summary>
        /// Whether this command should be considered for execution-state save/load.
        /// </summary>
        bool ReexecutableOnLoad { get; }

        void Execute();

        /// <summary>
        /// Called when the parent Block is stopped while this is the executing command.
        /// </summary>
        void OnStopExecuting();

        /// <summary>
        /// Called when the Reset command resets the Block's commands.
        /// </summary>
        void OnReset();

        string GetSummary();
        string GetSearchableContent();
        string GetHelpText();

        /// <summary>
        /// The color of the command's entry in editor lists.
        /// </summary>
        UnityEngine.Color GetButtonColor();

        bool OpenBlock();
        bool CloseBlock();

        /// <summary>
        /// Indent depth, which If/While/etc. pairs read at runtime to find their End.
        /// </summary>
        int IndentLevel { get; set; }
    }

    /// <summary>
    /// Optional execution-flow behavior (Continue / jump / stopping parent).
    /// </summary>
    public interface ICommandFlowControl
    {
        void Continue();
        void Continue(sbyte nextCommandIndex);
        void StopParentBlock();
        void OnStopExecuting();
    }

    /// <summary>
    /// Optional lifecycle callbacks used by editor/runtime orchestration.
    /// </summary>
    public interface ICommandLifecycleCallbacks
    {
        void OnCommandAdded();
        void OnCommandRemoved();
        void OnEnter();
        void OnExit();
        void OnReset();
    }

    /// <summary>
    /// Optional graph-link metadata (references to other blocks).
    /// </summary>
    public interface IBlockConnectedCommand
    {
        void GetConnectedBlocks(ref IList<IBlock> toPopulate);
    }

    /// <summary>
    /// Optional variable-reference metadata.
    /// </summary>
    public interface IVariableReferencingCommand
    {
        bool HasReference(IVariable variable);
    }

    /// <summary>
    /// Optional debug/location metadata.
    /// </summary>
    public interface ICommandLocationInfo
    {
        string GetLocationIdentifier();
    }
}