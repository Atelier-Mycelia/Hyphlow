using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers how a BlockManager hands out Block ids. Commands such as Call save their
    /// target as an id, so a Block that changes id breaks every reference to it.
    /// </summary>
    public class BlockManagerIdTests
    {
        private GameObject _blockHolder;
        private BlockManager _manager;

        [SetUp]
        public void SetUp()
        {
            _blockHolder = new GameObject("BlockManagerIdTests_Blocks");
            _blockHolder.hideFlags = HideFlags.HideAndDontSave;

            // We use a bare BlockManager because BlockManagerComponent.Refresh clears the
            // manager first, which would hide problems with refreshing a filled one.
            _manager = new BlockManager();
        }

        [TearDown]
        public void TearDown()
        {
            _manager.Dispose();
            if (_blockHolder != null)
            {
                UnityObj.DestroyImmediate(_blockHolder);
            }

            _blockHolder = null;
            _manager = null;
        }

        private Block AddBlockWithId(byte id)
        {
            Block block = _blockHolder.AddComponent<Block>();
            block.ItemId = id;
            _manager.Add(block, triggerSignals: false);
            return block;
        }

        [Test]
        public void Refresh_OnFilledManager_KeepsEveryBlockId()
        {
            Block first = AddBlockWithId(11);
            Block second = AddBlockWithId(12);
            Block third = AddBlockWithId(13);

            _manager.Refresh();
            _manager.Refresh();

            Assert.AreEqual(11, first.ItemId);
            Assert.AreEqual(12, second.ItemId);
            Assert.AreEqual(13, third.ItemId);
        }

        [Test]
        public void Refresh_OnFilledManager_StillFindsBlocksByTheirIds()
        {
            Block first = AddBlockWithId(11);
            Block second = AddBlockWithId(12);

            _manager.Refresh();
            _manager.Refresh();

            Assert.AreSame(first, _manager.GetBlock((byte)11));
            Assert.AreSame(second, _manager.GetBlock((byte)12));
        }

        [Test]
        public void Refresh_WithDuplicateId_DoesNotTakeALaterBlocksId()
        {
            Block original = AddBlockWithId(5);
            Block duplicate = AddBlockWithId(6);
            Block later = AddBlockWithId(1);
            // 1 is the first id the manager would hand out, and a later Block has it
            duplicate.ItemId = 5;

            _manager.Refresh();

            Assert.AreEqual(5, original.ItemId);
            Assert.AreEqual(1, later.ItemId);
            Assert.AreNotEqual(original.ItemId, duplicate.ItemId);
            Assert.AreNotEqual(later.ItemId, duplicate.ItemId);
        }

        [Test]
        public void Refresh_WithInvalidId_OnlyChangesThatBlock()
        {
            Block valid = AddBlockWithId(11);
            Block invalid = AddBlockWithId(12);
            invalid.ItemId = Block.InvalidId;

            _manager.Refresh();

            Assert.AreEqual(11, valid.ItemId);
            Assert.AreNotEqual(Block.InvalidId, invalid.ItemId);
            Assert.AreNotEqual(valid.ItemId, invalid.ItemId);
        }
    }
}
