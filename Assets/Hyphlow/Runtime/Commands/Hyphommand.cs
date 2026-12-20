using AtMycelia.Amanita;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Plain C# successor to the MonoBehaviour <see cref="Command"/>. Lives inside its Block
    /// through [SerializeReference] instead of being a component of its own, which keeps scenes
    /// smaller and skips the MonoBehaviour overhead.
    ///
    /// Since it isn't a component, Unity doesn't drive it. Its host Block is expected to:
    /// <list type="bullet">
    /// <item>assign <see cref="ParentBlock"/>, <see cref="CommandIndex"/> and
    /// <see cref="ItemId"/> (none of the first two are serialized, which avoids a reference
    /// from the command back to its own container)</item>
    /// <item>call <see cref="Refresh"/> whenever its commands might have gone stale</item>
    /// </list>
    ///
    /// To make one: subclass this, mark the subclass [Serializable] (that attribute isn't
    /// inherited), add a <see cref="CommandInfoAttribute"/>, do the work in
    /// <see cref="OnEnter"/> and call <see cref="Continue()"/> when done. Commands that wait
    /// should use <see cref="StartCoroutine"/>, and clean up in <see cref="OnStopExecuting"/>.
    ///
    /// [SerializeReference] stores the full type name, so a renamed or moved subclass needs
    /// [MovedFrom] or existing data will fail to load.
    /// </summary>
    [Serializable]
    public abstract class Hyphommand : ICommand, IVariableReference, IOnPreCutHandler
    {
        [SerializeField, HideInInspector] protected byte _itemId = 0;
        [SerializeField, HideInInspector] protected int _indentLevel;
        [SerializeField, HideInInspector] protected bool _enabled = true;

        [NonSerialized] protected string _errorMessage = "";
        [NonSerialized] protected IBlock _parentBlock;
        [NonSerialized] private bool _isExecuting;

        #region Identity

        /// <summary>
        /// Unique identifier for this command, unique within its Block.
        /// </summary>
        public virtual byte ItemId
        {
            get { return _itemId; }
            set { _itemId = value; }
        }

        object IHasItemId.ItemId
        {
            get => ItemId;
            set
            {
                if (value is byte byteVal)
                {
                    ItemId = byteVal;
                    return;
                }

                _logMessage = $"ItemId must be of type byte, but was {value?.GetType().Name}.";
                throw new InvalidCastException(_logMessage);
            }
        }

        /// <summary>
        /// The type name without the "Command" suffix, same as legacy Commands.
        /// </summary>
        public virtual string Name
        {
            get
            {
                string typeName = GetType().Name;
                if (typeName.EndsWith("Command"))
                {
                    typeName = typeName.Substring(0, typeName.Length - "Command".Length);
                }
                return typeName;
            }
            set
            {
                _logMessage = $"Command name is derived from the class name and " +
                    $"cannot be set directly. Attempted to set name to '{value}'.";
                Debug.LogError(_logMessage);
            }
        }

        protected string _logMessage = null; // For convenience in subclasses

        public virtual string LocationIdentifier
        {
            get
            {
                if (UnityNull.IsNullOrDestroyed(_parentBlock))
                {
                    return "";
                }

                string fcName = _parentBlock.GetFlowchart().name,
                blockName = _parentBlock.BlockName,
                typeName = GetType().Name;
                return $"{fcName}:{blockName}.{typeName}#{CommandIndex}";
            }
        }

        #endregion

        #region Ownership

        /// <summary>
        /// The Block that owns this Command. Assigned by that Block; not serialized.
        /// </summary>
        public virtual IBlock ParentBlock
        {
            get { return _parentBlock; }
            set { _parentBlock = value; }
        }

        public virtual Flowchart GetFlowchart()
        {
            return UnityNull.IsAlive(_parentBlock) ?
                _parentBlock.ParentFlowchart :
                null;
        }

        /// <summary>
        /// Index of the command in the parent Block's command list.
        /// </summary>
        public virtual sbyte CommandIndex { get; set; }

        #endregion

        #region State

        public virtual bool Enabled
        {
            get { return _enabled; }
            set { _enabled = value; }
        }

        public virtual bool SkipExecution => !Enabled;

        /// <summary>
        /// Indent depth of the command. Commands are indented inside If, While, etc. sections.
        /// </summary>
        public virtual int IndentLevel
        {
            get { return _indentLevel; }
            set { _indentLevel = value; }
        }

        public virtual string ErrorMessage => _errorMessage;

        /// <summary>
        /// Set to true by the parent Block's execution while the command is executing.
        /// </summary>
        public virtual bool IsExecuting
        {
            get { return _isExecuting; }
            set
            {
                if (_isExecuting == value)
                {
                    return;
                }

                _isExecuting = value;
                if (!_isExecuting)
                {
                    OnStopExecuting();
                }
            }
        }

        /// <summary>
        /// Timer used to control the appearance of the execution icon in the editor.
        /// </summary>
        public virtual float ExecutionIconTimer { get; set; }

        /// <summary>
        /// For commands with too much polymorphic state for Unity's SerializedProperty system
        /// to copy normally. See <see cref="Command.NonStandardPaste"/>.
        /// </summary>
        public virtual bool NonStandardPaste => false;

        /// <summary>
        /// Whether instances of this command should have their execution states saved and
        /// loaded by a save system.
        /// </summary>
        public virtual bool ReexecutableOnLoad => true;

        #endregion

        #region Execution

        public event Action<ICommand> ExecStarted = delegate { };
        public event Action<ICommand> ExecEnded = delegate { };

        /// <summary>
        /// Called by the Block's execution. Subclasses normally override
        /// <see cref="OnEnter"/> instead.
        /// </summary>
        public virtual void Execute()
        {
            OnEnter();
        }

        /// <summary>
        /// Called when this command starts execution. Overrides do their work, then call
        /// <see cref="Continue()"/> (immediately, or once whatever they wait for is done).
        /// </summary>
        public virtual void OnEnter()
        {
            ExecStarted(this);
            CommandSignals.ExecStarted(this);
        }

        /// <summary>
        /// Called when this command ends execution.
        /// </summary>
        public virtual void OnExit()
        {
            ExecEnded(this);
            CommandSignals.ExecEnded(this);
        }

        /// <summary>
        /// Ends execution of this command and continues at the next command. A no-op if the
        /// Block has already been stopped.
        /// </summary>
        public virtual void Continue()
        {
            if (IsExecuting)
            {
                Continue(CommandIndex + 1);
            }
        }

        public event Action<ICommand> StartedContinue = delegate { };

        /// <summary>
        /// Ends execution of this command and continues at a specific command index.
        /// </summary>
        public virtual void Continue(int nextCommandIndex)
        {
            OnExit();
            if (UnityNull.IsAlive(_parentBlock))
            {
                _parentBlock.NextExecCmdIndex = nextCommandIndex;
            }
            StartedContinue(this);
        }

        /// <summary>
        /// Called when the parent Block has been told to stop while this command is the one
        /// executing. Terminate asynchronous operations and clean up here.
        /// </summary>
        public virtual void OnStopExecuting()
        {

        }

        /// <summary>
        /// Called when this command is reset by the Reset command.
        /// </summary>
        public virtual void OnReset()
        {

        }

        /// <summary>
        /// Runs a coroutine on the parent Flowchart, since a POCO can't run its own. It stops
        /// when the Flowchart's GameObject is deactivated. Returns null when there's no active
        /// GameObject to run on.
        /// </summary>
        protected Coroutine StartCoroutine(IEnumerator routine)
        {
            Flowchart flowchart = GetFlowchart();
            if (flowchart == null || !flowchart.gameObject.activeInHierarchy)
            {
                return null;
            }

            return flowchart.StartCoroutine(routine);
        }

        protected void StopCoroutine(Coroutine coroutine)
        {
            Flowchart flowchart = GetFlowchart();
            if (flowchart != null && coroutine != null)
            {
                flowchart.StopCoroutine(coroutine);
            }
        }

        #endregion

        #region Editor hooks

        /// <summary>
        /// Should execute when this Command is added to a Block.
        /// </summary>
        public virtual void OnCommandAdded(IBlock parentBlock)
        {

        }

        /// <summary>
        /// Should execute when this Command is removed from a Block.
        /// </summary>
        public virtual void OnCommandRemoved(IBlock parentBlock)
        {

        }

        public virtual void OnPreCut()
        {
            Refresh();
        }

        public virtual bool OpenBlock()
        {
            return false;
        }

        public virtual bool CloseBlock()
        {
            return false;
        }

        public virtual void GetConnectedBlocks(ref IList<IBlock> toPopulate)
        {

        }

        public virtual bool HasReference(IVariable variable)
        {
            return false;
        }

        #endregion

        #region Display

        public virtual string GetSummary()
        {
            return "";
        }

        public virtual string GetSearchableContent()
        {
            return GetSummary();
        }

        public virtual string GetHelpText()
        {
            return "";
        }

        /// <summary>
        /// The default color that rows showing off instances of this Command 
        /// go with. This can be overridden by whatever uxml for this 
        /// Command (if any) is used to display such rows.
        /// </summary>
        /// <returns></returns>
        public virtual Color GetButtonColor()
        {
            return Color.white;
        }

        public virtual bool IsPropertyVisible(string propertyName)
        {
            return true;
        }

        public virtual bool IsReorderableArray(string propertyName)
        {
            return false;
        }

        #endregion

        #region Variable datas

        /// <summary>
        /// Called by the Block when its serialized data changes, such as through the inspector.
        /// </summary>
        public virtual void Validate()
        {
        }

        /// <summary>
        /// Keeps the command's VariableDatas stable. Called by the Block whenever it refreshes.
        /// </summary>
        public virtual void Refresh()
        {
            RefreshVariableDataCache();
            AssertOwnership();
            RefreshVariableDatas();
        }

        /// <summary>
        /// Child classes add their VariableDatas to <see cref="_variableDataCache"/> here, so the
        /// base class can give them an owner and refresh them.
        /// </summary>
        protected virtual void RefreshVariableDataCache()
        {
            _variableDataCache ??= new List<IVariableData>();
            _variableDataCache.Clear();
        }

        [NonSerialized] protected IList<IVariableData> _variableDataCache = new List<IVariableData>();

        protected virtual void RefreshVariableDatas()
        {
            for (int i = 0; i < _variableDataCache.Count; i++)
            {
                var refreshable = _variableDataCache[i] as IRefreshable;
                refreshable?.Refresh();
            }
        }

        protected virtual void AssertOwnership()
        {
            Flowchart flowchart = GetFlowchart();
            for (int i = 0; i < _variableDataCache.Count; i++)
            {
                IVariableData current = _variableDataCache[i];

                // Only set an owner if there is none, so datas can point at another
                // Flowchart's variables.
                if (current.VarRef != null &&
                    UnityNull.IsNullOrDestroyed(current.VarOwner))
                {
                    current.VarOwner = current.VarRef.Owner;
                }

                // Not ??=: a destroyed owner (a Flowchart, say) isn't null to C#
                if (UnityNull.IsNullOrDestroyed(current.VarOwner))
                {
                    current.VarOwner = flowchart;
                }
            }
        }

        protected static IStringVarSubstitutor StringVarSubstituter => HyphlowConstants.DefaultStringVarSubstitutor;

        #endregion

        public override string ToString()
        {
            string result = $"{GetType().Name} Command (ItemId: {ItemId})";
            if (UnityNull.IsNullOrDestroyed(_parentBlock))
            {
                return result;
            }

            result += $" on Block {_parentBlock.BlockName}";
            if (_parentBlock.ParentFlowchart != null)
            {
                result += $", Flowchart: {_parentBlock.ParentFlowchart.name}";
            }
            return result;
        }
    }
}
