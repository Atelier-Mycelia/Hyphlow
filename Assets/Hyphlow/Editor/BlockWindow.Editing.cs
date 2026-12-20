using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// The BlockWindow's editing side: adding, deleting, moving and toggling Commands, and the
    /// OK / Cancel / Apply staging around them.
    /// </summary>
    public partial class BlockWindow
    {
        #region Staging

        // Everything the window changes happens inside the Undo group that starts here.
        // Cancel reverts down to it; Apply starts a new one.
        private int _editGroup;

        private void StartNewEditGroup()
        {
            Undo.IncrementCurrentGroup();
            _editGroup = Undo.GetCurrentGroup();
            CaptureBaseline();
            SetPending(false);
        }

        /// <summary>
        /// Whether the Block differs from how it was when the window opened on it or last applied.
        /// </summary>
        public bool HasPendingEdits => hasUnsavedChanges;

        // What the Block looked like when the window opened on it or last applied; "pending" means
        // it differs from this
        private BlockState _baseline;

        private void CaptureBaseline()
        {
            _baseline = _block != null ?
                BlockState.Capture(_block) :
                null;
        }

        /// <summary>
        /// Looks at the Block itself: edits are pending only if it differs from the baseline, so
        /// nothing that merely fired an event (or set a value to what it was) counts.
        /// </summary>
        internal void RefreshPending()
        {
            SetPending(_baseline != null && _baseline.DiffersFromSource());
        }

        // For bound fields, which write to the Block just after their events go out
        private void RefreshPendingSoon()
        {
            _root?.schedule.Execute(RefreshPending);
        }

        private void SetPending(bool pending)
        {
            bool changed = hasUnsavedChanges != pending;
            hasUnsavedChanges = pending;
            saveChangesMessage = "The Block Window has edits that haven't been applied.";
            UpdateButtonStates();
            if (changed)
            {
                BlockWindowSignals.PendingEditsChanged(this, pending);
            }
        }

        /// <summary>
        /// Writes the pending edits to the Block. They're already on it; this makes them the new
        /// point Cancel goes back to.
        /// </summary>
        public void Apply()
        {
            if (_block == null)
            {
                return;
            }

            _serialized?.ApplyModifiedProperties();
            EditorUtility.SetDirty(_block);
            StartNewEditGroup();
            BlockWindowSignals.EditsApplied(this, _block);
        }

        /// <summary>
        /// Throws away everything done since the last Apply (or since the Block was opened).
        /// </summary>
        public void Discard()
        {
            if (_block == null)
            {
                return;
            }

            Undo.RevertAllDownToGroup(_editGroup);
            _serialized?.Update();
            CaptureBaseline();
            SetPending(false);
            RefreshAll();
            BlockWindowSignals.EditsDiscarded(this, _block);
        }

        // These two are what Unity's own "unsaved changes" prompt on closing calls
        public override void SaveChanges()
        {
            Apply();
            base.SaveChanges();
        }

        public override void DiscardChanges()
        {
            Discard();
            base.DiscardChanges();
        }

        private bool ResolveEditsBeforeLeaving()
        {
            int choice = EditorUtility.DisplayDialogComplex("Block Window",
                $"Apply the edits to {_block.BlockName}?", "Apply", "Discard", "Cancel");
            switch (choice)
            {
                case 0:
                    Apply();
                    return true;
                case 1:
                    Discard();
                    return true;
                default:
                    return false;
            }
        }

        private void OnUndoRedo()
        {
            if (_block == null || _root == null)
            {
                return;
            }

            _serialized?.Update();
            RefreshAll();
            RefreshPending();
        }

        #endregion Staging

        #region Buttons

        private void SetUpButtons()
        {
            Wire(_addButton, ShowAddMenu);
            Wire(_deleteButton, DeleteSelected);
            Wire(_eventHandlerButton, ShowEventHandlerDropdown);
            Wire(_okButton, () =>
            {
                Apply();
                Close();
            });
            Wire(_cancelButton, () =>
            {
                Discard();
                Close();
            });
            Wire(_applyButton, Apply);

            Wire(_copyButton, CopySelected);
            Wire(_pasteButton, Paste);

            void Wire(Button button, Action onClick)
            {
                if (button != null)
                {
                    button.clicked += onClick;
                }
            }
        }

        private void UpdateButtonStates()
        {
            _applyButton?.SetEnabled(hasUnsavedChanges);
            _deleteButton?.SetEnabled(_selected.Count > 0);
            _copyButton?.SetEnabled(_selected.Count > 0);
            _pasteButton?.SetEnabled(_block != null && BlockWindowClipboard.instance.HasCommands);
            _addButton?.SetEnabled(_block != null);
        }

        #endregion Buttons

        #region Event handler

        private void ShowEventHandlerDropdown()
        {
            if (_block == null)
            {
                return;
            }

            // The window may have moved on to another Block by the time something's picked
            Block openedFor = _block;
            var dropdown = new EventHandlerDropdown(openedFor.EventHandler?.GetType(),
                _eventHandlerButton.worldBound.width, handlerType =>
                {
                    if (openedFor == _block)
                    {
                        SetEventHandler(handlerType);
                    }
                });
            UnityEditor.PopupWindow.Show(_eventHandlerButton.worldBound, dropdown);
        }

        /// <summary>
        /// Swaps the Block's handler for one of the given type, or removes it when the type is
        /// null. Picking the type it already has keeps the handler and its settings.
        /// </summary>
        internal void SetEventHandler(Type handlerType)
        {
            if (_block == null || _block.EventHandler?.GetType() == handlerType)
            {
                return;
            }

            _serialized.ApplyModifiedProperties();
            EventSelectorPopupWindowContent.SetHandler(_block, handlerType);
            _serialized.Update();
            ShowTrigger();
            RefreshPending();
        }

        #endregion Event handler

        #region Editing commands

        /// <summary>
        /// Runs a change to the Block with Undo recording it, then brings the window up to date.
        /// </summary>
        private void Edit(string undoName, Action<Block> change, bool rebuildList = true)
        {
            if (_block == null)
            {
                return;
            }

            Undo.RecordObject(_block, undoName);
            change(_block);
            UpdateIndents(_block);
            EditorUtility.SetDirty(_block);
            PrefabUtility.RecordPrefabInstancePropertyModifications(_block);
            _serialized.Update();
            RefreshPending();
            RefreshRows(rebuildList);
        }

        // Adding, deleting, pasting and moving can all change what's nested inside what, and the
        // Ifs and Ends find each other by indent
        private static void UpdateIndents(Block block)
        {
            // Legacy Commands keep their own indent, so Undo has to hear about each of them
            Command[] legacy = block.CommandList.OfType<Command>()
                .Where(command => command != null)
                .ToArray();
            Undo.RecordObjects(legacy, "Update Indents");
            block.UpdateIndentLevels();
            foreach (Command command in legacy)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(command);
            }
        }

        internal void AddCommandOfType(Type commandType, int index)
        {
            ICommand added = null;
            Edit("Add Command", block =>
            {
                if (typeof(Command).IsAssignableFrom(commandType))
                {
                    added = Undo.AddComponent(block.gameObject, commandType) as Command;
                }
                else
                {
                    added = (Hyphommand)Activator.CreateInstance(commandType);
                }

                int clamped = Mathf.Clamp(index, 0, block.CommandList.Count);
                block.Insert(added, (sbyte)clamped, true);
            });

            int row = added != null ?
                IndexOfReference(_rows, added) :
                -1;
            if (row >= 0)
            {
                _commandList.SetSelection(row);
                _commandList.ScrollToItem(row);
            }
        }

        internal void DeleteSelected()
        {
            var toDelete = new List<ICommand>(_selected);
            if (toDelete.Count == 0)
            {
                return;
            }

            int firstRow = IndexOfReference(_rows, toDelete[0]);
            Edit("Delete Command", block =>
            {
                foreach (ICommand command in toDelete)
                {
                    block.Remove(command, true);
                    if (command is Command legacy)
                    {
                        Undo.DestroyObjectImmediate(legacy);
                    }
                }
            });

            ClearSelection();
            if (_rows.Count > 0)
            {
                _commandList.SetSelection(Mathf.Min(firstRow, _rows.Count - 1));
            }
        }

        #region Clipboard

        internal void CopySelected()
        {
            if (_selected.Count == 0)
            {
                return;
            }

            _serialized.ApplyModifiedProperties();
            foreach (ICommand command in _selected)
            {
                (command as IRefreshable)?.Refresh();
            }

            BlockWindowClipboard.instance.Copy(_selected);
            UpdateButtonStates();
            foreach (ICommand command in _selected)
            {
                BlockWindowSignals.CommandCopied(this, command);
            }
        }

        internal void CutSelected()
        {
            foreach (ICommand command in _selected)
            {
                (command as IOnPreCutHandler)?.OnPreCut();
            }

            CopySelected();
            DeleteSelected();
        }

        /// <summary>
        /// Inserts the clipboard's Commands after the selection, or at the bottom when there is none.
        /// </summary>
        internal void Paste()
        {
            InsertCopies("Paste Command", BlockWindowClipboard.instance.Commands);
        }

        /// <summary>
        /// Copy and paste in one, leaving the clipboard as it was.
        /// </summary>
        internal void DuplicateSelected()
        {
            InsertCopies("Duplicate Command", new List<ICommand>(_selected));
        }

        private void InsertCopies(string undoName, IReadOnlyList<ICommand> sources)
        {
            if (_block == null || sources.Count == 0)
            {
                return;
            }

            _serialized.ApplyModifiedProperties();
            int insertAt = InsertionIndex();
            var added = new List<ICommand>();
            Edit(undoName, block =>
            {
                for (int i = 0; i < sources.Count; i++)
                {
                    ICommand copy = BlockWindowClipboard.Clone(sources[i], block.gameObject);
                    int index = Mathf.Clamp(insertAt + i, 0, block.CommandList.Count);
                    // No OnCommandAdded: that sets up a brand new Command, and some add
                    // empty entries to their lists there
                    CommandSignals.PreCommandAdded(copy, block);
                    block.Insert(copy, (sbyte)index, false);
                    CommandSignals.CommandAdded(copy, block);
                    added.Add(copy);
                }
            });

            List<int> rows = RowsOf(added);
            if (rows.Count > 0)
            {
                _commandList.SetSelection(rows);
                _commandList.ScrollToItem(rows[rows.Count - 1]);
            }
        }

        #endregion Clipboard

        internal void ToggleEnabled(ICommand command)
        {
            SetEnabled(new[] { command }, !command.Enabled);
        }

        /// <summary>
        /// Disables the selected Commands, or enables them all if every one is disabled already.
        /// </summary>
        internal void ToggleSelectedEnabled()
        {
            SetEnabled(_selected.ToArray(), !_selected.Any(command => command.Enabled));
        }

        private void SetEnabled(IReadOnlyList<ICommand> commands, bool enabled)
        {
            Edit("Toggle Command Enabled", block =>
            {
                foreach (ICommand command in commands)
                {
                    if (command is Command legacy)
                    {
                        Undo.RecordObject(legacy, "Toggle Command Enabled");
                    }

                    command.Enabled = enabled;
                }
            });
        }

        internal void OnCommandReordered(int fromIndex, int toIndex)
        {
            // The list has already moved the row; this makes the Block match it. When several
            // rows are dragged, this comes once for each, so the list mustn't be rebuilt yet
            Edit("Move Command", block => block.MoveCommand(fromIndex, toIndex), false);
        }

        private int InsertionIndex()
        {
            int lastSelectedRow = _selected.Count > 0 ?
                IndexOfReference(_rows, _selected[_selected.Count - 1]) :
                -1;
            return lastSelectedRow >= 0 ?
                lastSelectedRow + 1 :
                _rows.Count;
        }

        private void OnListKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Delete && _selected.Count > 0)
            {
                DeleteSelected();
                evt.StopPropagation();
            }
        }

        // Ctrl/Cmd + X, C, V and D reach the focused element as these, not as key presses
        private void OnValidateListCommand(ValidateCommandEvent evt)
        {
            if (ActionFor(evt.commandName) != null)
            {
                evt.StopPropagation();
                evt.imguiEvent?.Use();
            }
        }

        private void OnExecuteListCommand(ExecuteCommandEvent evt)
        {
            Action action = ActionFor(evt.commandName);
            if (action != null)
            {
                action();
                evt.StopPropagation();
            }
        }

        private Action ActionFor(string commandName)
        {
            switch (commandName)
            {
                case "Copy": return CopySelected;
                case "Cut": return CutSelected;
                case "Paste": return Paste;
                case "Duplicate": return DuplicateSelected;
                default: return null;
            }
        }

        private void BuildContextMenu(ContextualMenuPopulateEvent evt)
        {
            if (_block == null)
            {
                return;
            }

            int insertAt = InsertionIndex();
            foreach (KeyValuePair<Type, CommandInfoAttribute> entry in GetAddableCommands())
            {
                Type type = entry.Key;
                evt.menu.AppendAction($"Add Command/{MenuPathOf(entry.Value)}",
                    _ => AddCommandOfType(type, insertAt));
            }

            var pasteStatus = BlockWindowClipboard.instance.HasCommands ?
                DropdownMenuAction.Status.Normal :
                DropdownMenuAction.Status.Disabled;
            evt.menu.AppendSeparator();
            if (_selected.Count == 0)
            {
                evt.menu.AppendAction("Paste", _ => Paste(), pasteStatus);
                return;
            }

            evt.menu.AppendAction("Cut", _ => CutSelected());
            evt.menu.AppendAction("Copy", _ => CopySelected());
            evt.menu.AppendAction("Paste", _ => Paste(), pasteStatus);
            evt.menu.AppendAction("Duplicate", _ => DuplicateSelected());
            evt.menu.AppendSeparator();
            bool anyEnabled = _selected.Any(command => command.Enabled);
            evt.menu.AppendAction(anyEnabled ? "Disable" : "Enable", _ => ToggleSelectedEnabled());
            evt.menu.AppendAction("Delete", _ => DeleteSelected());
        }

        #endregion Editing commands

        #region Add menu

        private void ShowAddMenu()
        {
            if (_block == null)
            {
                return;
            }

            int insertAt = InsertionIndex();
            var menu = new GenericMenu();
            foreach (KeyValuePair<Type, CommandInfoAttribute> entry in GetAddableCommands())
            {
                Type type = entry.Key;
                menu.AddItem(new GUIContent(MenuPathOf(entry.Value)), false,
                    () => AddCommandOfType(type, insertAt));
            }

            menu.DropDown(_addButton.worldBound);
        }

        private static string MenuPathOf(CommandInfoAttribute info)
        {
            return string.IsNullOrEmpty(info.Category) ?
                info.CommandName :
                $"{info.Category}/{info.CommandName}";
        }

        /// <summary>
        /// Legacy Commands and Hyphommands both, with the same name-and-priority filtering the
        /// old Command selector does, so a Hyphommand with a higher priority replaces its legacy twin.
        /// </summary>
        private List<KeyValuePair<Type, CommandInfoAttribute>> GetAddableCommands()
        {
            var types = AllInstantiatableCmdTypes();
            
            var cmdInfoAttrs = BlockEditor.GetFilteredCommandInfoAttribute(types);
            
            IReadOnlyList<string> hiddenByUserRequest = GetHiddenByUserReq();

            List<KeyValuePair<Type, CommandInfoAttribute>> filtered =
                cmdInfoAttrs.ToList();
            filtered.Sort(BlockEditor.CompareCommandAttributes);
            filtered.RemoveAll(ShouldBeHiddenFromUser);
            bool ShouldBeHiddenFromUser(KeyValuePair<Type, CommandInfoAttribute> pair)
            {
                var attr = pair.Value;
                bool userWantsItHidden = hiddenByUserRequest != null && 
                hiddenByUserRequest.Contains(attr.CommandName);
                return !BlockEditor.IsListedForUser(pair.Key, attr) || userWantsItHidden;
            }
            
            return filtered;
        }

        internal static List<Type> AllInstantiatableCmdTypes()
        {
            var allLegacyCmdTypes = TypeCache.GetTypesDerivedFrom<Command>();
            var allHyphommandTypes = TypeCache.GetTypesDerivedFrom<Hyphommand>();

            var allConcreteLegacyTypes = allLegacyCmdTypes.Where(t => !t.IsAbstract);
            var allConcreteHyphommandTypes = allHyphommandTypes.Where(t => !t.IsAbstract);
            
            var result = new List<Type>();
            result.AddRange(allConcreteLegacyTypes);
            result.AddRange(allConcreteHyphommandTypes);

            return result;
        }

        /// <summary>
        /// The elements are the Command names.
        /// </summary>
        internal IReadOnlyList<string> GetHiddenByUserReq()
        {
            Flowchart fc = _block != null ?
                _block.GetFlowchart() :
                null;
            IReadOnlyList<string> result = null;
            if (fc != null && fc.EditorQol != null)
            {
                var edQol = fc.EditorQol;
                result = edQol.CommandsToHide;
            }
            result ??= new List<string>();
            return result;
        }

        #endregion Add menu
    }
}
