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
            SetPending(false);
        }

        /// <summary>
        /// Whether there are edits that Apply hasn't written yet.
        /// </summary>
        public bool HasPendingEdits => hasUnsavedChanges;

        private void MarkPending()
        {
            SetPending(true);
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
        }

        #endregion Staging

        #region Buttons

        private void SetUpButtons()
        {
            Wire(_addButton, ShowAddMenu);
            Wire(_deleteButton, DeleteSelected);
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

            // Command copying comes later; the clipboard doesn't know POCO commands yet
            _copyButton?.SetEnabled(false);
            _pasteButton?.SetEnabled(false);
            _eventHandlerButton?.SetEnabled(false);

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
            _deleteButton?.SetEnabled(_selectedCommand != null);
            _addButton?.SetEnabled(_block != null);
        }

        #endregion Buttons

        #region Editing commands

        /// <summary>
        /// Runs a change to the Block with Undo recording it, then brings the window up to date.
        /// </summary>
        private void Edit(string undoName, Action<Block> change)
        {
            if (_block == null)
            {
                return;
            }

            Undo.RecordObject(_block, undoName);
            change(_block);
            EditorUtility.SetDirty(_block);
            PrefabUtility.RecordPrefabInstancePropertyModifications(_block);
            _serialized.Update();
            MarkPending();
            RefreshRows();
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
            ICommand toDelete = _selectedCommand;
            if (toDelete == null)
            {
                return;
            }

            int row = IndexOfReference(_rows, toDelete);
            Edit("Delete Command", block =>
            {
                block.Remove(toDelete, true);
                if (toDelete is Command legacy)
                {
                    Undo.DestroyObjectImmediate(legacy);
                }
            });

            ClearSelection();
            if (_rows.Count > 0)
            {
                _commandList.SetSelection(Mathf.Min(row, _rows.Count - 1));
            }
        }

        internal void ToggleEnabled(ICommand command)
        {
            Edit("Toggle Command Enabled", block =>
            {
                if (command is Command legacy)
                {
                    Undo.RecordObject(legacy, "Toggle Command Enabled");
                }

                command.Enabled = !command.Enabled;
            });
        }

        internal void OnCommandReordered(int fromIndex, int toIndex)
        {
            // The list has already moved the row; this makes the Block match it
            Edit("Move Command", block => block.MoveCommand(fromIndex, toIndex));
        }

        private int InsertionIndex()
        {
            int selectedRow = _selectedCommand != null ?
                IndexOfReference(_rows, _selectedCommand) :
                -1;
            return selectedRow >= 0 ?
                selectedRow + 1 :
                _rows.Count;
        }

        private void OnListKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Delete && _selectedCommand != null)
            {
                DeleteSelected();
                evt.StopPropagation();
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

            if (_selectedCommand == null)
            {
                return;
            }

            ICommand target = _selectedCommand;
            evt.menu.AppendSeparator();
            evt.menu.AppendAction(target.Enabled ? "Disable" : "Enable", _ => ToggleEnabled(target));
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
            var types = new List<Type>();
            types.AddRange(TypeCache.GetTypesDerivedFrom<Command>().Where(t => !t.IsAbstract));
            types.AddRange(TypeCache.GetTypesDerivedFrom<Hyphommand>().Where(t => !t.IsAbstract));

            List<KeyValuePair<Type, CommandInfoAttribute>> filtered =
                BlockEditor.GetFilteredCommandInfoAttribute(types).ToList();
            filtered.Sort(BlockEditor.CompareCommandAttributes);

            Flowchart flowchart = _block != null ?
                _block.GetFlowchart() :
                null;
            IReadOnlyList<string> hidden = flowchart?.EditorQol?.CommandsToHide;
            filtered.RemoveAll(pair => !pair.Value.VisibleToUser ||
                (hidden != null && hidden.Contains(pair.Value.CommandName)));
            return filtered;
        }

        #endregion Add menu
    }
}
