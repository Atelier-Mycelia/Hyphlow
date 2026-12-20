using System.Collections;
using System.Collections.Generic;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using UnityEngine.TestTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.BlockWindowTests
{
    /// <summary>
    /// Covers the BlockWindow showing and editing a Block that holds legacy Commands and
    /// Hyphommands together, and its Apply / Discard staging.
    /// </summary>
    public class BlockWindowEditingTests
    {
        private GameObject _fcHolder;
        private Flowchart _flowchart;
        private Block _block;
        private BlockWindow _window;

        [SetUp]
        public void SetUp()
        {
            BlockWindowClipboard.instance.Clear();
            _fcHolder = new GameObject("BlockWindowEditingTests_Flowchart");
            _flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            if (_window != null)
            {
                _window.Discard();
                _window.Close();
            }

            BlockWindowClipboard.instance.Clear();

            if (_fcHolder != null)
            {
                UnityObj.DestroyImmediate(_fcHolder);
            }

            _window = null;
            _fcHolder = null;
            _flowchart = null;
            _block = null;
        }

        private void AddLegacy(string label)
        {
            var cmd = _fcHolder.AddComponent<RecordingCommand>();
            cmd.label = label;
            _block.Add(cmd, false);
        }

        private void AddPoco(string label)
        {
            _block.Add(new RecordingHyphommand { label = label }, false);
        }

        private void OpenWindow()
        {
            _window = BlockWindow.ShowFor(_block);
        }

        private string RowOrder()
        {
            var labels = new List<string>();
            foreach (ICommand row in _window.Rows)
            {
                labels.Add(row.GetSummary());
            }

            return string.Join(",", labels);
        }

        [Test]
        public void SetEventHandler_AddsChangesAndRemovesTheHandler()
        {
            OpenWindow();

            _window.SetEventHandler(typeof(GameStarted));
            Assert.IsInstanceOf<GameStarted>(_block.EventHandler);
            Assert.IsTrue(_window.HasPendingEdits);

            _window.SetEventHandler(typeof(KeyPressed));
            Assert.IsInstanceOf<KeyPressed>(_block.EventHandler);

            _window.SetEventHandler(null);
            Assert.IsNull(_block.EventHandler);
        }

        [Test]
        public void SetEventHandler_WithTheSameType_KeepsTheHandler()
        {
            var handler = new KeyPressed();
            _block.EventHandler = handler;
            OpenWindow();

            _window.SetEventHandler(typeof(KeyPressed));

            Assert.AreSame(handler, _block.EventHandler);
            Assert.IsFalse(_window.HasPendingEdits);
        }

        [Test]
        public void Discard_PutsTheOldHandlerBack()
        {
            _block.EventHandler = new KeyPressed();
            OpenWindow();
            _window.SetEventHandler(typeof(GameStarted));

            _window.Discard();

            Assert.IsInstanceOf<KeyPressed>(_block.EventHandler);
            Assert.IsFalse(_window.HasPendingEdits);
        }

        [Test]
        public void EventHandlerDropdown_ListsNoneThenHandlersByCategory()
        {
            var rows = EventHandlerDropdown.BuildRows(EventSelectorPopupWindowContent.Entries, "");

            Assert.AreEqual(EventHandlerDropdown.NoneText, rows[0].Text);
            Assert.IsTrue(rows.Exists(row => row.Type == typeof(GameStarted)));
            int heading = rows.FindIndex(row => row.IsHeading && row.Text == "Input");
            int keyPressed = rows.FindIndex(row => row.Type == typeof(KeyPressed));
            Assert.That(heading, Is.GreaterThan(0).And.LessThan(keyPressed));
            var headings = rows.FindAll(row => row.IsHeading).ConvertAll(row => row.Text);
            CollectionAssert.AllItemsAreUnique(headings);
        }

        [Test]
        public void EventHandlerDropdown_SearchKeepsOnlyMatches()
        {
            var rows = EventHandlerDropdown.BuildRows(EventSelectorPopupWindowContent.Entries,
                "key press");

            Assert.AreEqual(2, rows.Count, "A heading and the one match");
            Assert.AreEqual(typeof(KeyPressed), rows[1].Type);
        }

        [Test]
        public void ShowFor_ListsLegacyAndPocoCommandsInOrder()
        {
            AddLegacy("a");
            AddPoco("b");
            AddLegacy("c");

            OpenWindow();

            Assert.AreSame(_block, _window.TargetBlock);
            Assert.AreEqual("a,b,c", RowOrder());
        }

        [Test]
        public void AddingAHyphommand_PutsItAfterTheSelection_AndMarksEditsPending()
        {
            AddLegacy("a");
            AddLegacy("c");
            OpenWindow();
            Assert.IsFalse(_window.HasPendingEdits);

            _window.AddCommandOfType(typeof(RecordingHyphommand), 1);

            Assert.AreEqual(3, _block.CommandList.Count);
            Assert.IsInstanceOf<RecordingHyphommand>(_block.CommandList[1]);
            Assert.AreEqual(3, _window.Rows.Count);
            Assert.IsTrue(_window.HasPendingEdits);
            Assert.AreSame(_block.CommandList[1], _window.SelectedCommand);
        }

        [Test]
        public void Discard_RevertsAddedCommandsOfBothKinds()
        {
            AddLegacy("a");
            OpenWindow();

            _window.AddCommandOfType(typeof(RecordingHyphommand), 1);
            _window.AddCommandOfType(typeof(RecordingCommand), 2);
            Assert.AreEqual(3, _block.CommandList.Count);

            _window.Discard();

            Assert.AreEqual(1, _block.CommandList.Count);
            Assert.AreEqual(1, _fcHolder.GetComponents<RecordingCommand>().Length);
            Assert.IsFalse(_window.HasPendingEdits);
            Assert.AreEqual(1, _window.Rows.Count);
        }

        [Test]
        public void Apply_KeepsEarlierEditsOutOfALaterDiscard()
        {
            OpenWindow();
            _window.AddCommandOfType(typeof(RecordingHyphommand), 0);

            _window.Apply();
            Assert.IsFalse(_window.HasPendingEdits);

            _window.AddCommandOfType(typeof(RecordingHyphommand), 1);
            _window.Discard();

            Assert.AreEqual(1, _block.CommandList.Count);
        }

        [Test]
        public void DeletingAHyphommand_RemovesItFromTheBlock()
        {
            AddPoco("a");
            AddPoco("b");
            OpenWindow();

            _window.AddCommandOfType(typeof(RecordingHyphommand), 2);
            _window.DeleteSelected();

            Assert.AreEqual("a,b", RowOrder());
            Assert.AreEqual(2, _block.CommandList.Count);
        }

        [Test]
        public void DeletingALegacyCommand_DestroysItsComponent()
        {
            AddLegacy("a");
            AddLegacy("b");
            OpenWindow();

            _window.AddCommandOfType(typeof(RecordingCommand), 2);
            Assert.AreEqual(3, _fcHolder.GetComponents<RecordingCommand>().Length);
            _window.DeleteSelected();

            Assert.AreEqual(2, _fcHolder.GetComponents<RecordingCommand>().Length);
            Assert.AreEqual(2, _block.CommandList.Count);
        }

        [Test]
        public void Reordering_MovesTheCommandInTheBlock()
        {
            AddPoco("a");
            AddLegacy("b");
            AddPoco("c");
            OpenWindow();

            _window.OnCommandReordered(0, 2);

            Assert.AreEqual("b,c,a", RowOrder());
            Assert.IsTrue(_window.HasPendingEdits);
        }

        [Test]
        public void ToggleEnabled_DisablesAHyphommand_AndDiscardBringsItBack()
        {
            AddPoco("a");
            OpenWindow();

            _window.ToggleEnabled(_block.CommandList[0]);
            Assert.IsFalse(_block.CommandList[0].Enabled);

            _window.Discard();
            Assert.IsTrue(_block.CommandList[0].Enabled);
        }

        private void Select(params int[] rows)
        {
            _window.rootVisualElement.Q<ListView>("CommandList").SetSelection(rows);
        }

        [Test]
        public void SelectingSeveral_ListsThemInRowOrder_WithNoSingleSelection()
        {
            AddPoco("a");
            AddLegacy("b");
            AddPoco("c");
            OpenWindow();

            Select(2, 0);

            Assert.IsNull(_window.SelectedCommand);
            CollectionAssert.AreEqual(new[] { _block.CommandList[0], _block.CommandList[2] },
                _window.SelectedCommands);
        }

        [Test]
        public void DeletingSeveral_RemovesBothKinds()
        {
            AddPoco("a");
            AddLegacy("b");
            AddPoco("c");
            OpenWindow();
            Select(0, 1);

            _window.DeleteSelected();

            Assert.AreEqual("c", RowOrder());
            Assert.AreEqual(0, _fcHolder.GetComponents<RecordingCommand>().Length);
        }

        [Test]
        public void CopyAndPaste_PutsSeparateCopiesAfterTheSelection()
        {
            AddPoco("a");
            AddLegacy("b");
            AddPoco("c");
            OpenWindow();
            Select(0, 1);
            _window.CopySelected();
            Select(2);

            _window.Paste();

            Assert.AreEqual("a,b,c,a,b", RowOrder());
            Assert.AreNotSame(_block.CommandList[0], _block.CommandList[3]);
            Assert.AreNotSame(_block.CommandList[1], _block.CommandList[4]);
            var ids = new HashSet<byte>();
            foreach (ICommand command in _block.CommandList)
            {
                Assert.IsTrue(ids.Add(command.ItemId), "Every Command needs its own id");
            }

            Assert.AreEqual(2, _window.SelectedCommands.Count, "The pasted ones get selected");
            Assert.AreEqual(2, _fcHolder.GetComponents<RecordingCommand>().Length);
        }

        [Test]
        public void Paste_UsesTheCommandsAsTheyWereWhenCopied()
        {
            AddPoco("a");
            AddLegacy("b");
            OpenWindow();
            Select(0, 1);
            _window.CopySelected();
            ((RecordingHyphommand)_block.CommandList[0]).label = "changed";
            ((RecordingCommand)_block.CommandList[1]).label = "changed";
            _window.DeleteSelected();

            _window.Paste();

            Assert.AreEqual("a,b", RowOrder());
        }

        [Test]
        public void CutThenPasteIntoAnotherBlock_MovesTheCommands()
        {
            AddPoco("a");
            AddLegacy("b");
            var other = _flowchart.CreateBlock(Vector2.zero) as Block;
            other.BlockName = "OtherBlock";
            OpenWindow();
            Select(0, 1);

            _window.CutSelected();
            Assert.AreEqual(0, _block.CommandList.Count);
            _window.Apply();
            BlockSignals.BlockLeftClicked(other, new Event());
            _window.Paste();

            Assert.AreEqual("a,b", RowOrder());
            Assert.AreSame(other, _window.TargetBlock);
            Assert.AreSame(other, other.CommandList[0].ParentBlock);
        }

        [Test]
        public void Duplicate_LeavesTheClipboardAlone_AndDiscardRemovesTheCopies()
        {
            AddPoco("a");
            AddLegacy("b");
            OpenWindow();
            Select(0, 1);

            _window.DuplicateSelected();

            Assert.AreEqual("a,b,a,b", RowOrder());
            Assert.IsFalse(BlockWindowClipboard.instance.HasCommands);
            _window.Discard();
            Assert.AreEqual("a,b", RowOrder());
            Assert.AreEqual(1, _fcHolder.GetComponents<RecordingCommand>().Length);
        }

        [Test]
        public void TogglingAMixedSelection_DisablesAll_ThenEnablesAll()
        {
            AddPoco("a");
            AddLegacy("b");
            _block.CommandList[0].Enabled = false;
            OpenWindow();
            Select(0, 1);

            _window.ToggleSelectedEnabled();
            Assert.IsFalse(_block.CommandList[1].Enabled);

            _window.ToggleSelectedEnabled();
            Assert.IsTrue(_block.CommandList[0].Enabled);
            Assert.IsTrue(_block.CommandList[1].Enabled);
        }

        [UnityTest]
        public IEnumerator ClickingARowsSummary_LandsOnTheRow()
        {
            AddPoco("a summary to click on");
            OpenWindow();
            var list = _window.rootVisualElement.Q<ListView>("CommandList");
            TextField summary = null;
            for (int i = 0; i < 20 && (summary == null || summary.worldBound.width <= 0); i++)
            {
                _window.Repaint();
                yield return null;
                summary = list.Q<TextField>("SummaryField");
            }

            VisualElement picked = summary.panel.Pick(summary.worldBound.center);

            Assert.IsNotNull(picked);
            Assert.IsFalse(picked == summary || summary.Contains(picked),
                "The summary field mustn't take the click");
            Assert.IsTrue(list.Contains(picked));
        }

        [UnityTest]
        public IEnumerator CopyAndPasteShortcuts_ReachTheList()
        {
            AddPoco("a");
            OpenWindow();
            var list = _window.rootVisualElement.Q<ListView>("CommandList");
            yield return null;
            _window.Focus();
            list.Focus();
            Select(0);
            yield return null;

            _window.SendEvent(EditorGUIUtility.CommandEvent("Copy"));
            yield return null;
            _window.SendEvent(EditorGUIUtility.CommandEvent("Paste"));
            yield return null;

            Assert.AreEqual("a,a", RowOrder());
        }

        [Test]
        public void PastingANestedCommandOutsideAnIf_DropsItsIndent()
        {
            AddPoco("a");
            AddLegacy("b");
            _block.CommandList[0].IndentLevel = 1;
            _block.CommandList[1].IndentLevel = 1;
            var other = _flowchart.CreateBlock(Vector2.zero) as Block;
            other.BlockName = "OtherBlock";
            OpenWindow();
            Select(0, 1);
            _window.CopySelected();
            BlockSignals.BlockLeftClicked(other, new Event());

            _window.Paste();

            Assert.AreEqual(0, other.CommandList[0].IndentLevel);
            Assert.AreEqual(0, other.CommandList[1].IndentLevel);
        }

        [Test]
        public void PuttingCommandsBetweenAnIfAndItsEnd_IndentsThem()
        {
            OpenWindow();
            _window.AddCommandOfType(typeof(If), 0);
            _window.AddCommandOfType(typeof(End), 1);

            _window.AddCommandOfType(typeof(RecordingHyphommand), 1);
            _window.AddCommandOfType(typeof(RecordingCommand), 2);

            Assert.AreEqual(1, _block.CommandList[1].IndentLevel);
            Assert.AreEqual(1, _block.CommandList[2].IndentLevel);
            Assert.AreEqual(0, _block.CommandList[3].IndentLevel);
        }

        [Test]
        public void ClickingAnotherBlock_MakesAnOpenWindowFollowIt()
        {
            AddPoco("a");
            var other = _flowchart.CreateBlock(Vector2.zero) as Block;
            other.BlockName = "OtherBlock";
            other.Add(new RecordingHyphommand { label = "x" }, false);
            other.Add(new RecordingHyphommand { label = "y" }, false);
            OpenWindow();
            Assert.AreEqual(1, _window.Rows.Count);

            BlockSignals.BlockLeftClicked(other, new Event());

            Assert.AreSame(other, _window.TargetBlock);
            Assert.AreEqual(2, _window.Rows.Count);
        }

        [Test]
        public void JustOpening_LeavesNoPendingEdits_NoMatterHowOftenItRechecks()
        {
            AddLegacy("a");
            AddPoco("b");
            OpenWindow();

            _window.RefreshPending();
            _window.RefreshPending();

            Assert.IsFalse(_window.HasPendingEdits);
        }

        [Test]
        public void ChangeToTheBlockMadeOutsideTheWindow_IsPending_UntilItIsPutBack()
        {
            AddPoco("a");
            OpenWindow();

            _block.BlockName = "Renamed";
            _window.RefreshPending();
            Assert.IsTrue(_window.HasPendingEdits);

            _block.BlockName = "TestBlock";
            _window.RefreshPending();
            Assert.IsFalse(_window.HasPendingEdits);
        }
    }
}
