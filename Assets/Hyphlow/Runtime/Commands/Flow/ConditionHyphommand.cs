using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Base for the plain C# Ifs, loops and so on. Named apart from the legacy
    /// <see cref="Condition"/> so subclasses of either never get mistaken for the other.
    /// </summary>
    [Serializable]
    public abstract class ConditionHyphommand : Hyphommand
    {
        [NonSerialized] protected End _endCommand;

        public override bool NonStandardPaste => true;

        public override void OnEnter()
        {
            base.OnEnter();
            if (UnityNull.IsNullOrDestroyed(ParentBlock))
            {
                return;
            }

            // A loop needs its End to know where to jump back from
            _logMessage = null;
            if (IsLooping && !EnsureRequiredEnd())
            {
                _logMessage = $"{LocationIdentifier} is looping but has no matching End command";
                Debug.LogError(_logMessage);
                Continue();
                return;
            }

            if (!HasNeededProperties())
            {
                _logMessage = $"{LocationIdentifier} cannot run due to missing required properties";
                Debug.LogError(_logMessage);
                Continue();
                return;
            }

            // Make sure execution got to this Else If honestly, not by falling through
            if (IsElseIf && !DoesPassElifSanityCheck())
            {
                MoveToEnd();
                return;
            }

            EvaluateAndContinue();
        }

        public virtual bool IsLooping => false;

        /// <summary>
        /// For commands that need an End to work. Loops also tell the End where to loop back to.
        /// </summary>
        protected virtual bool EnsureRequiredEnd()
        {
            if (_endCommand == null)
            {
                _endCommand = FindOurEndCommand();

                if (_endCommand == null)
                {
                    _logMessage = $"{LocationIdentifier}, could not find closing End command and thus cannot loop.";
                    Debug.LogError(_logMessage);
                    return false;
                }
            }

            if (IsLooping)
            {
                _endCommand.Loop = true;
                _endCommand.LoopBackIndex = CommandIndex;
            }
            return true;
        }

        protected End FindOurEndCommand()
        {
            return FindMatchingEndCommand(this);
        }

        /// <summary>
        /// Finds the End that closes the given command, or null if there is none.
        /// </summary>
        public static End FindMatchingEndCommand(ICommand startCommand)
        {
            if (UnityNull.IsNullOrDestroyed(startCommand.ParentBlock))
            {
                return null;
            }

            int indent = startCommand.IndentLevel;
            var commands = startCommand.ParentBlock.CommandList;
            for (int i = startCommand.CommandIndex + 1; i < commands.Count; ++i)
            {
                ICommand commandEl = commands[i];
                if (commandEl.IndentLevel == indent)
                {
                    if (commandEl is End end)
                    {
                        return end;
                    }
                }
                else if (commandEl.IndentLevel < indent)
                {
                    // Left the section without finding an End: bad data or user error
                    return null;
                }
            }

            return null;
        }

        /// <summary>
        /// Child classes report whether they can be evaluated at all.
        /// </summary>
        protected virtual bool HasNeededProperties() { return true; }

        /// <summary>
        /// Declares that the child class implements an 'else if', which needs special handling.
        /// </summary>
        public virtual bool IsElseIf => false;

        /// <summary>
        /// Makes sure this Else If came from a failed If or Else If at the same indent level.
        /// </summary>
        protected virtual bool DoesPassElifSanityCheck()
        {
            ICommand previous = ParentBlock.GetPreviousActiveCommand();
            if (previous == null ||
                previous.IndentLevel != IndentLevel)
            {
                return false;
            }

            return previous is ConditionHyphommand { IsLooping: false };
        }

        /// <summary>
        /// Moves execution past the closing End of this command, looking for the End if it
        /// isn't known yet. Stops the Block if there is none (what the old behavior was too).
        /// </summary>
        public virtual void MoveToEnd()
        {
            _endCommand ??= FindOurEndCommand();

            if (_endCommand != null)
            {
                // Not looping anymore, in case the End gets run by index or the like
                _endCommand.Loop = false;
                Continue(_endCommand.CommandIndex + 1);
                return;
            }

            _logMessage = $"{LocationIdentifier} wants to move to end but no End command found, stopping block.";
            Debug.LogWarning(_logMessage);
            OnExit();
            ParentBlock.Stop();
        }

        /// <summary>
        /// Keeps child classes from having to handle erroneous arrivals, like fall through.
        /// </summary>
        protected virtual void EvaluateAndContinue()
        {
            PreEvaluate();

            if (EvaluateCondition())
            {
                OnTrue();
            }
            else
            {
                OnFalse();
            }
        }

        /// <summary>
        /// Called before <see cref="EvaluateCondition"/>, so child classes can gather what they need.
        /// </summary>
        protected virtual void PreEvaluate() { }

        /// <summary>
        /// If this returns true, <see cref="OnTrue"/> runs, else <see cref="OnFalse"/>.
        /// </summary>
        protected abstract bool EvaluateCondition();

        protected virtual void OnTrue()
        {
            Continue();
        }

        protected virtual void OnFalse()
        {
            // Loops only care about their End
            if (IsLooping)
            {
                MoveToEnd();
                return;
            }

            var commands = ParentBlock.CommandList;
            for (int i = CommandIndex + 1; i < commands.Count; ++i)
            {
                ICommand nextCommand = commands[i];
                if (nextCommand == null)
                {
                    continue;
                }

                // Only commands at this indent level can be our Else, Else If or End.
                // Disabled commands, comments and labels don't count.
                if (!nextCommand.Enabled ||
                    IsCommentOrLabel(nextCommand) ||
                    nextCommand.IndentLevel != IndentLevel)
                {
                    continue;
                }

                if (nextCommand is Else || nextCommand is End)
                {
                    if (i >= commands.Count - 1)
                    {
                        // Last command in the Block, so stop
                        OnExit();
                        ParentBlock.Stop();
                    }
                    else
                    {
                        // Run whatever follows the Else or End
                        Continue(nextCommand.CommandIndex + 1);
                    }
                    return;
                }

                if (nextCommand is ConditionHyphommand { IsElseIf: true })
                {
                    Continue(i);
                    return;
                }
            }

            // No matching End found, so just stop the Block
            OnExit();
            ParentBlock.Stop();
        }

        private static bool IsCommentOrLabel(ICommand command)
        {
            return command is Comment ||
                command is Legacy.Comment ||
                command is ILabel;
        }

        public override bool OpenBlock()
        {
            return true;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.ConditionalLogic;
        }
    }
}
