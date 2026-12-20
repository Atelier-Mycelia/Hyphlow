using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using UitkLabel = UnityEngine.UIElements.Label;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// RPG Maker event-window-style replacement for the BlockInspector. Meant to be used as a
    /// floating window locked to 1280x800 or 1280x1000; docking isn't supported.
    ///
    /// Unlike the old inspector, it handles plain C# <see cref="Hyphommand"/>s as well as
    /// legacy Commands. Edits are staged: they're made on the Block as the user goes, inside an
    /// Undo group of their own, which Cancel reverts and Apply starts afresh.
    /// </summary>
    public partial class BlockWindow : EditorWindow
    {
        [MenuItem("Window/Atelier Mycelia/Hyphlow/Block Window", priority = 2)]
        public static void BringUp()
        {
            BlockWindow window = GetWindow<BlockWindow>();
            window.titleContent = new GUIContent("Block Window");
            window.LockSize();
            window.Show();
            window.Focus();
        }

        private void LockSize()
        {
            Rect mainWindow = EditorGUIUtility.GetMainWindowPosition();
            // The taller layout only when it fits inside the editor with room for the title bar
            Vector2 size = mainWindow.height >= _tallSize.y + 40 ?
                _tallSize :
                _shortSize;

            minSize = size;
            maxSize = size;

            Vector2 topLeft = mainWindow.center - (size / 2f);
            position = new Rect(topLeft, size);
        }

        private static readonly Vector2 _tallSize = new Vector2(1280, 1000);
        private static readonly Vector2 _shortSize = new Vector2(1280, 800);

        /// <summary>
        /// Opens the window on the given Block.
        /// </summary>
        public static BlockWindow ShowFor(Block block)
        {
            BringUp();
            BlockWindow window = S;
            window._requestedBlock = block;
            if (window._root != null)
            {
                window.SetTarget(block);
            }

            return window;
        }

        /// <summary>
        /// The open BlockWindow, or null if there isn't one.
        /// </summary>
        public static BlockWindow S => _s;
        private static BlockWindow _s;

        /// <summary>
        /// The Block being edited, or null if there isn't one.
        /// </summary>
        public Block TargetBlock => _block;
        private Block _block;
        private Block _requestedBlock;
        private SerializedObject _serialized;

        /// <summary>
        /// Null unless exactly one Command is selected.
        /// </summary>
        public ICommand SelectedCommand => _selected.Count == 1 ?
            _selected[0] :
            null;

        /// <summary>
        /// In the order they're in on the Block.
        /// </summary>
        public IReadOnlyList<ICommand> SelectedCommands => _selected;
        private readonly List<ICommand> _selected = new List<ICommand>();

        protected virtual void OnEnable()
        {
            _s = this;
            SetSubs(true);
            BlockWindowSignals.Opened(this);
        }

        protected virtual void SetSubs(bool wantsSubsActive)
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            BlockSignals.BlockLeftClicked -= OnBlockLeftClicked;

            if (wantsSubsActive)
            {
                Undo.undoRedoPerformed += OnUndoRedo;
                BlockSignals.BlockLeftClicked += OnBlockLeftClicked;
            }
        }

        /// <summary>
        /// An open window follows the Block that was clicked, without grabbing focus or moving.
        /// Opening one is up to <see cref="BlockWindowOpener"/>.
        /// </summary>
        protected virtual void OnBlockLeftClicked(IBlock block, Event evt)
        {
            // Not a cast: a Block that isn't the MonoBehaviour kind can't be shown yet
            var clicked = block as Block;
            if (clicked != null && _root != null)
            {
                SetTarget(clicked);
            }
        }
//
        protected virtual void CreateGUI()
        {
            VisualTreeAsset shell = Resources.Load<VisualTreeAsset>(_shellPath);
            if (shell == null)
            {
                var warningLabel = new UitkLabel($"BlockWindow: no UXML found at Resources/{_shellPath}.");
                rootVisualElement.Add(warningLabel);
                return;
            }

            shell.CloneTree(rootVisualElement);
            _root = rootVisualElement.Q("BlockWindowRoot");
            _root.style.flexGrow = 1;

            _entryTemplate = Resources.Load<VisualTreeAsset>(_defaultEntryPath);
            _holderTemplate = Resources.Load<VisualTreeAsset>(_defaultHolderPath);

            QueryElements();
            InitFields();
            SetUpCommandList();
            SetUpButtons();

            Block first = _requestedBlock != null ?
                _requestedBlock :
                EditorSelectionTracker.PrimaryBlock as Block;
            SetTarget(first);
        }

        private const string _shellPath = "Editor/Uxml/BlockWindow/BlockWindow";
        private const string _defaultEntryPath = "Editor/Uxml/BlockWindow/DefaultCommandEntry";
        private const string _defaultHolderPath = "Editor/Uxml/BlockWindow/DefaultCommandInputHolder";

        private VisualElement _root;
        private VisualTreeAsset _entryTemplate;
        private VisualTreeAsset _holderTemplate;

        private void QueryElements()
        {
            _scopeField = _root.Q<EnumField>("ScopeField");
            _triggerFoldout = _root.Q<Foldout>("TriggerFoldout");
            _descriptionFoldout = _root.Q<Foldout>("DescriptionFoldout");
            _descriptionField = _root.Q<TextField>("DescriptionField");
            _eventHandlerButton = _root.Q<Button>("EventHandlerButton");
            _triggerHolderSlot = _root.Q("TriggerHolderSlot");
            _commandNameLabel = _root.Q<UitkLabel>("CommandNameLabel");
            _commandHelpLabel = _root.Q<UitkLabel>("CommandHelpLabel");
            _inputHolderSlot = _root.Q("InputHolderSlot");
            _noSelectionLabel = _root.Q<UitkLabel>("NoSelectionLabel");
            _commandList = _root.Q<ListView>("CommandList");
            _itemIdLabel = _root.Q<UitkLabel>("ItemIdLabel");
            _addButton = _root.Q<Button>("AddButton");
            _deleteButton = _root.Q<Button>("DeleteButton");
            _copyButton = _root.Q<Button>("CopyButton");
            _pasteButton = _root.Q<Button>("PasteButton");
            _okButton = _root.Q<Button>("OkButton");
            _cancelButton = _root.Q<Button>("CancelButton");
            _applyButton = _root.Q<Button>("ApplyButton");
        }

        private EnumField _scopeField;
        private Foldout _triggerFoldout;
        private Foldout _descriptionFoldout;
        private TextField _descriptionField;
        private Button _eventHandlerButton;
        private VisualElement _triggerHolderSlot;
        private UitkLabel _commandNameLabel;
        private UitkLabel _commandHelpLabel;
        private VisualElement _inputHolderSlot;
        private UitkLabel _noSelectionLabel;
        private ListView _commandList;
        private UitkLabel _itemIdLabel;
        private Button _addButton;
        private Button _deleteButton;
        private Button _copyButton;
        private Button _pasteButton;
        private Button _okButton;
        private Button _cancelButton;
        private Button _applyButton;

        private void InitFields()
        {
            _scopeField?.Init(AccessScope.Public);

            _descriptionField?.RegisterValueChangedCallback(evt =>
            {
                RefreshDescriptionPreview(evt.newValue);
                RefreshPendingSoon();
            });

            // The bound header fields change the Block directly, so the window only has to notice.
            // Binding sets them too, which is why this compares values instead of trusting the event
            _root.Q<TextField>("BlockNameField")?.RegisterValueChangedCallback(_ => RefreshPendingSoon());
            _scopeField?.RegisterValueChangedCallback(_ => RefreshPendingSoon());
            _root.Q<IntegerField>("LoadPriorityField")?.RegisterValueChangedCallback(_ => RefreshPendingSoon());
            _root.Q<Toggle>("IncludeInSavesToggle")?.RegisterValueChangedCallback(_ => RefreshPendingSoon());
        }

        private void RefreshDescriptionPreview(string description)
        {
            if (_descriptionFoldout == null)
            {
                return;
            }

            string firstLine = string.IsNullOrEmpty(description) ?
                "" :
                description.Split('\n')[0];
            _descriptionFoldout.text = string.IsNullOrEmpty(firstLine) ?
                "Description" :
                $"Description: {firstLine}";
        }

        #region Target

        private void SetTarget(Block next)
        {
            bool alreadyShowing = ReferenceEquals(next, _block) && _serialized != null;
            if (alreadyShowing)
            {
                RefreshAll();
                return;
            }

            if (hasUnsavedChanges && !ResolveEditsBeforeLeaving())
            {
                return;
            }

            Block previous = _block;
            ClearSelection();
            _block = next;
            _requestedBlock = null;

            _root.Unbind();
            if (_block == null)
            {
                _serialized = null;
            }
            else
            {
                _serialized = new SerializedObject(_block);
                _root.Bind(_serialized);
            }

            StartNewEditGroup();
            RefreshAll();
            BlockWindowSignals.TargetBlockChanged(this, previous, _block);
        }

        private void RefreshAll()
        {
            bool hasBlock = !UnityNull.IsNullOrDestroyed(_block);
            _root.SetEnabled(hasBlock);
            if (!hasBlock)
            {
                _block = null;
                titleContent = new GUIContent("Block Window");
                _rows.Clear();
                _commandList.Rebuild();
                ShowSelectionInInspector();
                ShowTrigger();
                return;
            }

            titleContent = new GUIContent($"Block: {_block.BlockName}");
            RefreshDescriptionPreview(_block.Description);
            if (_itemIdLabel != null)
            {
                _itemIdLabel.text = $"ItemId: {_block.ItemId}";
            }

            RefreshRows();
            ShowTrigger();
        }

        private void ShowTrigger()
        {
            _triggerHolderSlot?.Clear();
            IEventHandler handler = _block != null ?
                _block.EventHandler :
                null;
            string name = handler != null ?
                handler.DisplayNameAboveBlock :
                "<None>";
            string summary = handler?.GetSummary();

            if (_eventHandlerButton != null)
            {
                _eventHandlerButton.text = name;
            }

            if (_triggerFoldout != null)
            {
                _triggerFoldout.text = string.IsNullOrEmpty(summary) ?
                    $"Trigger: {name}" :
                    $"Trigger: {name} ({summary})";
            }

            if (handler == null)
            {
                return;
            }

            if (handler is Hyphandler)
            {
                _triggerHolderSlot?.Add(MakeHolder(DrawHyphandlerFields));
            }
            else
            {
                _triggerHolderSlot?.Add(MakeHolder(() => EditorGUILayout.HelpBox(
                    "This is a legacy Event Handler component. Edit it in the Inspector, " +
                    "or convert it with Hyphration.", MessageType.Info)));
            }
        }

        private void DrawHyphandlerFields()
        {
            if (_serialized == null || _serialized.targetObject == null)
            {
                return;
            }

            _serialized.Update();
            SerializedProperty handler = _serialized.FindProperty("_hyphandler");
            if (handler != null && handler.propertyType == SerializedPropertyType.ManagedReference)
            {
                DrawChildren(handler);
            }

            ApplyAndMarkIfChanged();
        }

        #endregion Target

        #region Command list

        internal IReadOnlyList<ICommand> Rows => _rows;
        private readonly List<ICommand> _rows = new List<ICommand>();

        private void SetUpCommandList()
        {
            if (_commandList == null)
            {
                return;
            }

            _commandList.itemsSource = _rows;
            _commandList.makeItem = MakeEntry;
            _commandList.bindItem = BindEntry;
            _commandList.selectionChanged += OnSelectionChanged;
            _commandList.itemIndexChanged += OnCommandReordered;
            _commandList.AddManipulator(new ContextualMenuManipulator(BuildContextMenu));
            _commandList.RegisterCallback<KeyDownEvent>(OnListKeyDown);
            _commandList.RegisterCallback<ValidateCommandEvent>(OnValidateListCommand);
            _commandList.RegisterCallback<ExecuteCommandEvent>(OnExecuteListCommand);

            // Executing commands change while playing, and nothing tells the list
            _commandList.schedule.Execute(RefreshWhileExecuting).Every(250);
        }

        private void RefreshWhileExecuting()
        {
            if (Application.isPlaying && _block != null)
            {
                _commandList.RefreshItems();
            }
        }

        /// <param name="rebuild">
        /// False while the list is in the middle of reordering itself, which it keeps its own
        /// track of the selection through.
        /// </param>
        private void RefreshRows(bool rebuild = true)
        {
            _rows.Clear();
            if (_block != null)
            {
                IReadOnlyList<ICommand> commands = _block.CommandList;
                for (int i = 0; i < commands.Count; i++)
                {
                    if (!UnityNull.IsNullOrDestroyed(commands[i]))
                    {
                        _rows.Add(commands[i]);
                    }
                }
            }

            if (!rebuild)
            {
                _commandList.RefreshItems();
                SortByRow(_selected);
                return;
            }

            _commandList.Rebuild();

            // Keeps whichever of the selected Commands are still there
            var stillThere = new List<ICommand>(_selected);
            stillThere.RemoveAll(command => IndexOfReference(_rows, command) < 0);
            SortByRow(stillThere);
            _commandList.SetSelectionWithoutNotify(RowsOf(stillThere));
            if (stillThere.Count != _selected.Count)
            {
                SetSelected(stillThere);
            }
        }

        private void SortByRow(List<ICommand> commands)
        {
            commands.Sort((first, second) =>
                IndexOfReference(_rows, first).CompareTo(IndexOfReference(_rows, second)));
        }

        private List<int> RowsOf(IReadOnlyList<ICommand> commands)
        {
            var result = new List<int>();
            for (int i = 0; i < commands.Count; i++)
            {
                int row = IndexOfReference(_rows, commands[i]);
                if (row >= 0)
                {
                    result.Add(row);
                }
            }

            return result;
        }

        private static int IndexOfReference(List<ICommand> commands, ICommand toFind)
        {
            for (int i = 0; i < commands.Count; i++)
            {
                if (ReferenceEquals(commands[i], toFind))
                {
                    return i;
                }
            }

            return -1;
        }

        private VisualElement MakeEntry()
        {
            VisualElement entry = _entryTemplate != null ?
                _entryTemplate.CloneTree() :
                new UitkLabel("No entry template");
            LetClicksThrough(entry);
            return entry;
        }

        // Text fields take the clicks on them for themselves, so the row never got selected
        private static void LetClicksThrough(VisualElement entry)
        {
            entry.Query<TextField>().ForEach(field =>
            {
                field.Query<VisualElement>().ForEach(part =>
                {
                    part.pickingMode = PickingMode.Ignore;
                    part.focusable = false;
                });
            });
        }

        private const float _indentStep = 16f;

        private void BindEntry(VisualElement entry, int index)
        {
            if (index < 0 || index >= _rows.Count)
            {
                return;
            }

            ICommand command = _rows[index];
            bool hasError = !string.IsNullOrEmpty(command.ErrorMessage);
            string summary = hasError ?
                $"Error: {command.ErrorMessage}" :
                command.GetSummary();

            SetLabel("IndexLabel", index.ToString());
            SetLabel("NameLabel", DisplayNameOf(command));
            entry.Q<TextField>("SummaryField")?.SetValueWithoutNotify(summary);

            VisualElement indentSpacer = entry.Q("IndentSpacer");
            if (indentSpacer != null)
            {
                indentSpacer.style.width = command.IndentLevel * _indentStep;
            }

            // Only the default entry gets the solid GetButtonColor() fill; custom ones style their own
            VisualElement background = entry.Q("Background");
            if (background != null)
            {
                background.style.backgroundColor = command.GetButtonColor();
            }

            VisualElement entryRoot = entry.Q("CommandEntryRoot");
            entryRoot?.EnableInClassList("command-entry--disabled", !command.Enabled);
            entryRoot?.EnableInClassList("command-entry--executing", command.IsExecuting);
            entryRoot?.EnableInClassList("command-entry--error", hasError);

            void SetLabel(string name, string text)
            {
                UitkLabel label = entry.Q<UitkLabel>(name);
                if (label != null)
                {
                    label.text = text;
                }
            }
        }

        private static string DisplayNameOf(ICommand command)
        {
            CommandInfoAttribute info = CommandEditor.GetCommandInfo(command.GetType());
            return info != null ?
                info.CommandName :
                command.Name;
        }

        #endregion Command list

        #region Selection and inspection

        private void OnSelectionChanged(IEnumerable<object> selection)
        {
            var selected = new List<ICommand>();
            foreach (object item in selection)
            {
                if (item is ICommand command)
                {
                    selected.Add(command);
                }
            }

            SortByRow(selected);
            SetSelected(selected);
        }

        private void SetSelected(List<ICommand> selected)
        {
            ICommand previous = SelectedCommand;
            _selected.Clear();
            _selected.AddRange(selected);

            ShowSelectionInInspector();
            UpdateButtonStates();
            BlockWindowSignals.CommandSelectionChanged(this, previous, SelectedCommand);
        }

        private void ClearSelection()
        {
            _commandList?.ClearSelection();
            if (_selected.Count > 0)
            {
                SetSelected(new List<ICommand>());
            }
        }

        private void ShowSelectionInInspector()
        {
            ICommand command = SelectedCommand;
            _root.EnableInClassList("block-window--no-selection", command == null);
            _inputHolderSlot?.Clear();
            DisposeLegacyEditor();

            if (_noSelectionLabel != null)
            {
                _noSelectionLabel.text = _selected.Count > 1 ?
                    $"{_selected.Count} Commands selected." :
                    "Select a Command to edit it.";
            }

            if (command == null)
            {
                return;
            }

            CommandInfoAttribute info = CommandEditor.GetCommandInfo(command.GetType());
            if (_commandNameLabel != null)
            {
                _commandNameLabel.text = DisplayNameOf(command);
            }

            if (_commandHelpLabel != null)
            {
                string help = info != null ?
                    info.HelpText :
                    command.GetHelpText();
                _commandHelpLabel.text = help;
            }

            Flowchart flowchart = _block != null ? _block.GetFlowchart() : null;
            if (flowchart != null)
            {
                VariableRegistry.Rebuild(flowchart);
            }

            if (command is Command legacy)
            {
                _legacyEditor = UnityEditor.Editor.CreateEditor(legacy);
                _inputHolderSlot?.Add(MakeHolder(DrawLegacyFields));
            }
            else
            {
                _inputHolderSlot?.Add(MakeHolder(DrawHyphommandFields));
            }
        }

        private VisualElement MakeHolder(System.Action draw)
        {
            if (_holderTemplate == null)
            {
                return new UitkLabel("No input holder template");
            }

            VisualElement holder = _holderTemplate.CloneTree();
            IMGUIContainer imgui = holder.Q<IMGUIContainer>("ImguiFields");
            if (imgui != null)
            {
                imgui.onGUIHandler = draw;
            }

            return holder;
        }

        private UnityEditor.Editor _legacyEditor;

        private void DisposeLegacyEditor()
        {
            if (_legacyEditor != null)
            {
                DestroyImmediate(_legacyEditor);
                _legacyEditor = null;
            }
        }

        private void DrawLegacyFields()
        {
            if (_legacyEditor == null || _legacyEditor.target == null)
            {
                return;
            }

            EditorGUI.BeginChangeCheck();
            if (_legacyEditor is CommandEditor commandEditor)
            {
                commandEditor.DrawCommandGUI();
            }
            else
            {
                _legacyEditor.OnInspectorGUI();
            }

            if (EditorGUI.EndChangeCheck())
            {
                RefreshPending();
                RefreshSelectedRow();
            }
        }

        private void DrawHyphommandFields()
        {
            if (_serialized == null || _serialized.targetObject == null || SelectedCommand == null)
            {
                return;
            }

            int slot = HyphommandSlotOf(SelectedCommand);
            _serialized.Update();
            SerializedProperty list = _serialized.FindProperty("_hyphommands");
            bool slotExists = slot >= 0 && list != null && slot < list.arraySize;
            if (slotExists)
            {
                DrawChildren(list.GetArrayElementAtIndex(slot));
            }

            if (ApplyAndMarkIfChanged())
            {
                RefreshSelectedRow();
            }
        }

        /// <summary>
        /// Where the command sits among the Block's Hyphommands, which is its index in the
        /// serialized list, or -1 if it isn't one.
        /// </summary>
        private int HyphommandSlotOf(ICommand command)
        {
            int slot = 0;
            IReadOnlyList<ICommand> commands = _block.CommandList;
            for (int i = 0; i < commands.Count; i++)
            {
                if (ReferenceEquals(commands[i], command))
                {
                    return command is Hyphommand ?
                        slot :
                        -1;
                }

                if (commands[i] is Hyphommand)
                {
                    slot++;
                }
            }

            return -1;
        }

        private void DrawChildren(SerializedProperty parent)
        {
            var command = SelectedCommand as Hyphommand;
            SerializedProperty end = parent.GetEndProperty();
            SerializedProperty child = parent.Copy();
            bool enterChildren = true;
            while (child.NextVisible(enterChildren) && !SerializedProperty.EqualContents(child, end))
            {
                enterChildren = false;
                bool visible = command == null || command.IsPropertyVisible(child.name);
                if (visible)
                {
                    EditorGUILayout.PropertyField(child, true);
                }
            }
        }

        private bool ApplyAndMarkIfChanged()
        {
            bool changed = _serialized.ApplyModifiedProperties();
            if (changed)
            {
                RefreshPending();
            }

            return changed;
        }

        private void RefreshSelectedRow()
        {
            if (_commandList == null)
            {
                return;
            }

            // Summaries depend on the fields that were just edited
            _commandList.RefreshItems();
        }

        #endregion Selection and inspection

        protected virtual void OnDisable()
        {
            SetSubs(false);
        }

        // OnDestroy rather than OnDisable, since the latter also runs before every domain reload
        protected virtual void OnDestroy()
        {
            DisposeLegacyEditor();
            if (_s == this)
            {
                _s = null;
            }

            BlockWindowSignals.Closed(this);
        }
    }
}
