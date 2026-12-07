using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// A BlockReference whose Flowchart gets destroyed (deleted, or removed from a prefab
    /// instance) must act like it has no owner. A destroyed Flowchart still passes a C#
    /// type check, so it used to be kept as the owner, and asking it for the Block threw a
    /// MissingReferenceException (it broke the Block Inspector for any Call pointing there).
    /// </summary>
    public class BlockReferenceDestroyedOwnerTests
    {
        private GameObject _flowchartHolder;
        private Flowchart _flowchart;
        private IBlock _block;
        private BlockReference _reference;

        [SetUp]
        public void SetUp()
        {
            _flowchartHolder = new GameObject("BlockReferenceDestroyedOwnerTests_Flowchart");
            _flowchartHolder.hideFlags = HideFlags.HideAndDontSave;
            _flowchart = _flowchartHolder.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero);

            _reference = new BlockReference();
            _reference.Block = _block;
        }

        [TearDown]
        public void TearDown()
        {
            if (_flowchartHolder != null)
            {
                UnityObj.DestroyImmediate(_flowchartHolder);
            }

            _flowchartHolder = null;
            _flowchart = null;
            _block = null;
            _reference = null;
        }

        private void DestroyOwner()
        {
            UnityObj.DestroyImmediate(_flowchartHolder);
        }

        [Test]
        public void Block_WithLiveOwner_IsTheReferencedBlock()
        {
            Assert.AreSame(_block, _reference.Block);
            Assert.AreSame(_flowchart, _reference.BlockOwner);
        }

        [Test]
        public void Block_AfterOwnerIsDestroyed_IsNull()
        {
            DestroyOwner();

            IBlock found = null;
            Assert.DoesNotThrow(() => found = _reference.Block);
            Assert.IsNull(found);
        }

        [Test]
        public void BlockOwner_AfterOwnerIsDestroyed_IsNull()
        {
            DestroyOwner();

            Assert.IsNull(_reference.BlockOwner);
        }

        [Test]
        public void ItemId_AfterOwnerIsDestroyed_IsKept()
        {
            byte savedId = _reference.ItemId;

            DestroyOwner();
            _reference.Refresh();

            Assert.AreEqual(savedId, _reference.ItemId);
        }
    }
}
