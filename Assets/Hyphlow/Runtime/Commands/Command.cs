using AtMycelia.Amanita;
using AtMycelia.HyphaTween;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Base class for Commands. Commands can be added to Blocks to create an execution sequence.
    /// </summary>
    [ExecuteInEditMode]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public abstract class Command : MonoBehaviour, IVariableReference, IRefreshable, IOnPreCutHandler,
        ISerializationCallbackReceiver, ICommand, ICommandTorchPasser
    {
        [FormerlySerializedAs("commandId")]
        [FormerlySerializedAs("itemId")]
        [HideInInspector]
        [SerializeField] protected byte _itemId = 0;

        [HideInInspector]
        [FormerlySerializedAs("indentLevel")]
        [SerializeField] protected int _indentLevel;

        protected string _errorMessage = "";

        public virtual bool SkipExecution => Enabled == false;

        public virtual bool Enabled
        {
            get { return enabled; }
            set { enabled = value; }
        }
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
                string errorMessage = $"Command name is derived from the class name and " +
                    $"cannot be set directly. Attempted to set name to '{value}'.";
                Debug.LogError(errorMessage, this);
            }
        }

        /// <summary>
        /// This is for Commands that have too much polymorphic state for Unity's serializedProperty system to 
        /// copy over normally. Base implementation returns false. If overridden to return true, the editor will 
        /// use something else (maybe json) to make sure that the pasted copies of this Command type have the 
        /// state they should. This allows for correct copying of complex polymorphic data, at the cost of 
        /// maybe some performance and losing reference copying (i.e. if two fields reference the same object, 
        /// after pasting, they will reference two different but identical objects).
        /// </summary>
        public virtual bool NonStandardPaste => false;

        /// <summary>
        /// Whether or not instances of this Command should have their execution states saved and loaded
        /// by a save system.
        /// </summary>
        public virtual bool ReexecutableOnLoad => true;

        protected virtual void Awake()
        {
             // No-op for now
        }

        protected virtual void OnEnable()
        {
            RefreshForVarDataStability();
            UpgradeLegacyData();
        }

        /// <summary>
        /// For refreshing the Command's state so that things like var datas are stable
        /// and won't lose data or references when copying/pasting or doing other editor operations.
        /// </summary>
        public virtual void Refresh()
        {
            RefreshForVarDataStability();
        }

        public virtual void OnPreCut()
        {
            Refresh();
        }

        private void RefreshForVarDataStability()
        {
            bool thisIsInAScene = this.gameObject.scene.IsValid();
            if (!thisIsInAScene)
            {
                return;
            }
            EnsureVariableDataInstances();
            RefreshVariableDataCache();
            AssertOwnership();
            RefreshVariableDatas();
        }

        private void EnsureVariableDataInstances()
        {
            if (Application.isPlaying)
            {
                return;
            }
#if UNITY_EDITOR
            // We only want to do this in the editor, since at runtime, we expect the
            // VariableDatas to already be populated and don't want to risk overwriting anything.
            FieldInfo[] fields = GetType().GetFields(_editorBindingFlags);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                Type fieldType = field.FieldType;
                bool isVarDataField = _iVariableDataType.IsAssignableFrom(fieldType);
                if (!isVarDataField)
                {
                    continue;
                }

                if (fieldType.IsAbstract)
                {
                    continue;
                }

                bool fieldAlreadyValid = field.GetValue(this) != null;
                if (fieldAlreadyValid)
                {
                    continue;
                }

                object newVarData = Activator.CreateInstance(fieldType);
                if (newVarData != null)
                {
                    field.SetValue(this, newVarData);
                }
            }
#endif
        }

#if UNITY_EDITOR
        private static readonly BindingFlags _editorBindingFlags = BindingFlags.Instance | BindingFlags.Public 
            | BindingFlags.NonPublic;
        private static readonly Type _iVariableDataType = typeof(IVariableData);
#endif

        /// <summary>
        /// Helps keep VariableDatas stable during the editor and runtime.
        /// </summary>
        protected virtual void RefreshVariableDataCache()
        {
            // We expect child classes to add their VariableDatas to this list
            _variableDataCache ??= new List<IVariableData>(); // In case it was null during a unit test or something
            _variableDataCache.Clear();
        }

        protected IList<IVariableData> _variableDataCache = new List<IVariableData>();

        protected virtual void RefreshVariableDatas()
        {
            for (int i = 0; i < _variableDataCache.Count; i++)
            {
                var refreshable = _variableDataCache[i] as IRefreshable;
                refreshable?.Refresh();
            }
#if UNITY_EDITOR
            if (_variableDataCache.Count > 0)
            {
                UnityEditor.EditorUtility.SetDirty(this);
            }
#endif
        }
        protected virtual void AssertOwnership()
        {
            Flowchart fChart = GetFlowchart();
            for (int i = 0; i < _variableDataCache.Count; i++)
            {
                var currentVarData = _variableDataCache[i];

                // We only want to assert ownership if there is no owner already set.
                // We want to allow the variable datas to have other owners so
                // that we can have them refer said other owners' vars if needed.
                // Not ??=: a destroyed owner (a Flowchart, say) isn't null to C#
                if (currentVarData.VarRef != null &&
                    UnityNull.IsNullOrDestroyed(currentVarData.VarOwner))
                {
                    currentVarData.VarOwner = currentVarData.VarRef.Owner;
                    // ^For when the var assigned belongs to another Flowchart or something.
                }

                if (UnityNull.IsNullOrDestroyed(currentVarData.VarOwner))
                {
                    currentVarData.VarOwner = fChart;
                }
            }
        }

        #region Editor caches
#if UNITY_EDITOR
        
        protected IList<IVariable> _referencedVariables = new List<IVariable>();

        /// <summary>
        /// Called by OnValidate.
        /// 
        /// Child classes to specialise to add variable references to referencedVariables, 
        /// either directly or via the use of an IStringVarSubstitutor to parse strings
        /// for variable references.
        /// </summary>
        protected virtual void RefreshVariableCache()
        {
            // Not sure why, but sometimes, this gets set to null
            _referencedVariables?.Clear();
        }

#endif
        #endregion Editor caches


        /// <summary>
        /// Unique identifier for this command.
        /// Unique for this Flowchart.
        /// </summary>
        public virtual byte ItemId { get { return _itemId; } set { _itemId = value; } }

        /// <summary>
        /// Error message to display in the Command inspector.
        /// </summary>
        public virtual string ErrorMessage { get { return _errorMessage; } }

        /// <summary>
        /// Indent depth of the current Commands.
        /// Commands are indented inside If, While, etc. sections.
        /// </summary>
        public virtual int IndentLevel { get { return _indentLevel; } set { _indentLevel = value; } }

        /// <summary>
        /// Index of the command in the parent Block's Command list.
        /// </summary>
        public virtual sbyte CommandIndex { get; set; }

        /// <summary>
        /// Set to true by the parent Block while the Command is executing.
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

        private bool _isExecuting;

        /// <summary>
        /// Timer used to control appearance of execution icon in inspector.
        /// </summary>
        public virtual float ExecutionIconTimer { get; set; }

        /// <summary>
        /// Reference to the Block object that this Command belongs to.
        /// This reference is only populated at runtime and in the 
        /// editor when the block is selected.
        /// </summary>
        public virtual IBlock ParentBlock { get; set; }

        /// <summary>
        /// Returns the Flowchart that this command belongs to.
        /// </summary>
        public virtual Flowchart GetFlowchart()
        {
            if (UnityNull.IsAlive(ParentBlock))
            {
                return ParentBlock.ParentFlowchart;
            }

            var flowchart = GetComponent<Flowchart>();
            if (flowchart == null &&
                transform.parent != null)
            {
                flowchart = transform.parent.GetComponent<Flowchart>();
            }
            return flowchart;
        }

        /// <summary>
        /// Execute the command.
        /// </summary>
        public virtual void Execute()
        {
            OnEnter();
        }

        /// <summary>
        /// End execution of this command and continue execution at the next command.
        /// </summary>
        public virtual void Continue()
        {
            // This is a no-op if the Block has already been stopped
            if (IsExecuting)
            {
                Continue(CommandIndex + 1);
            }
        }

        public event Action<ICommand> StartedContinue = delegate { };

        /// <summary>
        /// End execution of this command and continue execution at a specific command index.
        /// </summary>
        public virtual void Continue(int nextCommandIndex)
        {
            OnExit();
            if (UnityNull.IsAlive(ParentBlock))
            {
                ParentBlock.NextExecCmdIndex = nextCommandIndex;
            }
            StartedContinue(this);
        }

        /// <summary>
        /// Called when the parent block has been requested to stop executing, and
        /// this command is the currently executing command.
        /// Use this callback to terminate any asynchronous operations and 
        /// cleanup state so that the command is ready to execute again later on.
        /// </summary>
        public virtual void OnStopExecuting()
        {}

        /// <summary>
        /// Called when the new command is added to a block in the editor.
        /// </summary>
        public virtual void OnCommandAdded(IBlock parentBlock)
        {}

        /// <summary>
        /// Called when the command is deleted from a block in the editor.
        /// </summary>
        public virtual void OnCommandRemoved(IBlock parentBlock)
        {}

        /// <summary>
        /// Called when this command starts execution.
        /// </summary>
        public virtual void OnEnter()
        {
            ExecStarted(this);
            CommandSignals.ExecStarted(this);
        }

        public event Action<ICommand> ExecStarted = delegate { };

        /// <summary>
        /// Called when this command ends execution.
        /// </summary>
        public virtual void OnExit()
        {
            ExecEnded(this);
            CommandSignals.ExecEnded(this);
        }

        public event Action<ICommand> ExecEnded = delegate { };

        /// <summary>
        /// Called when this command is reset. This happens when the Reset command is used.
        /// </summary>
        public virtual void OnReset()
        {}

        /// <summary>
        /// Populates a list with the Blocks that this command references.
        /// </summary>
        public virtual void GetConnectedBlocks(ref IList<IBlock> toPopulate)
        {}

        public virtual string LocationIdentifier
        {
            get
            {
                if (UnityNull.IsNullOrDestroyed(ParentBlock))
                {
                    return "";
                }
                string fcName = ParentBlock.GetFlowchart().name;
                string thisTypeName = this.GetType().Name;
                string indexStr = CommandIndex.ToString();

                return fcName + ":" + ParentBlock.BlockName + "." + thisTypeName + "#" + indexStr;
            }
        }

        /// <summary>
        /// Called by unity when script is loaded or its data changed by editor. Yes, this includes
        /// stuff like serializedObject.ApplyModifiedProperties(), which is why this func can get called
        /// before an editor func is done executing.
        /// </summary>
        protected virtual void OnValidate()
        {
            hideFlags = HideFlags.HideInInspector;
            RefreshForVarDataStability();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () =>
            {
                DelayedOnValidate();
            };
#endif
        }

        /// <summary>
        /// Returns the summary text to display in the command inspector.
        /// </summary>
        public virtual string GetSummary()
        {
            return "";
        }

        /// <summary>
        /// Returns the searchable content for searches on the flowchart window.
        /// </summary>
        public virtual string GetSearchableContent()
        {
            return GetSummary();
        }

        /// <summary>
        /// Returns the help text to display for this command.
        /// </summary>
        public virtual string GetHelpText()
        {
            return "";
        }

        /// <summary>
        /// Return true if this command opens a block of commands. Used for indenting commands.
        /// </summary>
        public virtual bool OpenBlock()
        {
            return false;
        }

        /// <summary>
        /// Return true if this command closes a block of commands. Used for indenting commands.
        /// </summary>
        public virtual bool CloseBlock()
        {
            return false;
        }

        /// <summary>
        /// Return the color for the command background in inspector.
        /// </summary>
        /// <returns>The button color.</returns>
        public virtual Color GetButtonColor()
        {
            return Color.white;
        }

        /// <summary>
        /// Returns true if the specified property should be displayed in the inspector. 
        /// This is useful for hiding certain properties based on the value of another property.
        /// </summary>
        public virtual bool IsPropertyVisible(string propertyName)
        {
            return true;
        }

        /// <summary>
        /// Returns true if the specified property should be displayed as a reorderable list in the inspector.
        /// This only applies for array properties and has no effect for non-array properties.
        /// </summary>
        public virtual bool IsReorderableArray(string propertyName)
        {
            return false;
        }

        /// <summary>
        /// Returns true if this command references the variable.
        /// Used to highlight variables in the variable list when a command is selected.
        /// </summary>
        public virtual bool HasReference(IVariable variable)
        {
            return false;
        }

        protected virtual IEnumerator WaitForTask(Task task, bool callContinueAfterwards = true)
        {
            while (!task.IsCompleted)
            {
                yield return null;
            }

            yield return null; // Just one more frame to ensure any follow-up actions are ready.
            if (callContinueAfterwards)
            {
                Continue();
            }
        }

        public virtual void OnBeforeSerialize()
        {
        }

        public virtual void OnAfterDeserialize()
        {
        }

        /// <summary>
        /// Legacy var ids were allowed to be 0 (which is now considered an invalid value),
        /// so we'll need to check for that and fix it if we see it. This is only needed for 
        /// Commands that reference variables using legacy var ids, and should be called in 
        /// OnAfterDeserializeBackwardsCompatibility. Command subclasses should
        /// override this as needed.
        /// </summary>
        protected virtual void EnsureLegacyVarIdsAreValid()
        {

        }

        /// <summary>
        /// Moves data saved by older versions (or Fungus) into the fields that replaced it.
        /// Runs as the Command is enabled, and when Hyphration migrates it. Overrides call
        /// the base first, and leave an old field alone if it can't be moved yet.
        /// </summary>
        public virtual void UpgradeLegacyData()
        {
            EnsureLegacyVarIdsAreValid();
        }

#if UNITY_EDITOR
        /// <summary>
        /// Whether Hyphration can replace this Command with its Hyphommand successor. That's
        /// when its own class carries <see cref="PassesTorchToAttribute"/>, never because it
        /// inherits from one that does. Override it for a Command that can't always be
        /// replaced, depending on how it's set up.
        /// </summary>
        public virtual bool HasTorchToPass =>
            GetType().IsDefined(typeof(PassesTorchToAttribute), inherit: false);

        /// <summary>
        /// Makes this Command's Hyphommand successor, with its settings, variable links and
        /// place in the Block (id, indent, enabled) carried over. What it hands over is shared
        /// with this Command, which is destroyed right after, and serializing the successor
        /// makes the copy.
        /// </summary>
        public virtual Hyphommand PassTheTorch()
        {
            var attribute = (PassesTorchToAttribute)Attribute.GetCustomAttribute(
                GetType(), typeof(PassesTorchToAttribute), inherit: false);
            if (attribute == null)
            {
                throw new InvalidOperationException(
                    $"{GetType().Name} has no successor to pass the torch to.");
            }

            var successor = (Hyphommand)Activator.CreateInstance(attribute.Successor);
            successor.ItemId = ItemId;
            successor.IndentLevel = IndentLevel;
            successor.Enabled = Enabled;
            FillSuccessor(successor);
            return successor;
        }

        /// <summary>
        /// Gives the successor what is particular to this Command. Overrides call the base first
        /// and then cast to their own successor.
        /// </summary>
        protected virtual void FillSuccessor(Hyphommand successor)
        {
        }
#endif

        /// <summary>
        /// Override this for OnValidate code that might need to do stuff like access GameObjects
        /// </summary>
        protected virtual void DelayedOnValidate()
        {
            
        }

        // Subclasses might need this to do tweens, so we provide a default one here.
        // Subclasses can override this if they want to use a different tween adapter.
        protected virtual DefaultTweenAdapter DefaultTweener => DefaultTweenAdapter.S;

        object IHasItemId.ItemId
        {
            get => ItemId;
            set
            {
                if (value is byte byteVal)
                {
                    ItemId = byteVal;
                }
                else
                {
                    string errorMessage = $"ItemId must be of type ushort, but was {value?.GetType().Name}.";
                    throw new InvalidCastException(errorMessage);
                }
            }
        }

        protected static IStringVarSubstitutor StringVarSubstituter => HyphlowConstants.DefaultStringVarSubstitutor;

        public override string ToString()
        {
            string result = $"{GetType().Name} Command (ItemId: {ItemId})";
            if (UnityNull.IsNullOrDestroyed(ParentBlock))
            {
                return result;
            }

            result += $" on Block {ParentBlock.BlockName}";
            if (ParentBlock.ParentFlowchart != null)
            {
                result += $", Flowchart: {ParentBlock.ParentFlowchart.name}";
            }
            return result;
        }
    }
}