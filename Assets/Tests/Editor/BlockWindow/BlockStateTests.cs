using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.BlockWindowTests
{
    /// <summary>
    /// Covers BlockState noticing real changes to a Block (settings, handler, commands of both
    /// kinds, down to their fields) and nothing else.
    /// </summary>
    public class BlockStateTests
    {
        private GameObject _fcHolder;
        private Flowchart _flowchart;
        private Block _block;
        private RecordingCommand _legacy;
        private RecordingHyphommand _poco;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("BlockStateTests_Flowchart");
            _flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";

            _legacy = _fcHolder.AddComponent<RecordingCommand>();
            _legacy.label = "legacy";
            _block.Add(_legacy, false);
            _poco = new RecordingHyphommand { label = "poco" };
            _block.Add(_poco, false);
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
            _fcHolder = null;
            _flowchart = null;
            _block = null;
        }

        [Test]
        public void UntouchedBlock_DoesNotDifferFromItsState()
        {
            BlockState state = BlockState.Capture(_block);

            Assert.IsFalse(state.DiffersFromSource());
            Assert.IsTrue(state.Matches(BlockState.Capture(_block)));
        }

        [Test]
        public void ChangedSettings_AreNoticed()
        {
            BlockState state = BlockState.Capture(_block);
            _block.BlockName = "Renamed";

            Assert.IsTrue(state.DiffersFromSource());
        }

        [Test]
        public void ChangedHyphommandField_IsNoticed()
        {
            BlockState state = BlockState.Capture(_block);
            _poco.label = "edited";

            Assert.IsTrue(state.DiffersFromSource());
        }

        [Test]
        public void ChangedLegacyCommandField_IsNoticed()
        {
            BlockState state = BlockState.Capture(_block);
            _legacy.label = "edited";

            Assert.IsTrue(state.DiffersFromSource());
        }

        [Test]
        public void DisablingACommand_IsNoticed()
        {
            BlockState state = BlockState.Capture(_block);
            _poco.Enabled = false;

            Assert.IsTrue(state.DiffersFromSource());
        }

        [Test]
        public void ReorderingAndAdding_AreNoticed()
        {
            BlockState state = BlockState.Capture(_block);
            _block.MoveCommand(0, 1);
            Assert.IsTrue(state.DiffersFromSource());

            _block.MoveCommand(1, 0);
            Assert.IsFalse(state.DiffersFromSource());

            _block.Add(new RecordingHyphommand(), false);
            Assert.IsTrue(state.DiffersFromSource());
        }

        [Test]
        public void ChangeThatIsPutBack_DoesNotCount()
        {
            BlockState state = BlockState.Capture(_block);

            _block.BlockName = "Renamed";
            _poco.label = "edited";
            Assert.IsTrue(state.DiffersFromSource());

            _block.BlockName = "TestBlock";
            _poco.label = "poco";
            Assert.IsFalse(state.DiffersFromSource());
        }
    }
}
