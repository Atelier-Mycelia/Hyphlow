using System.Collections.Generic;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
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
