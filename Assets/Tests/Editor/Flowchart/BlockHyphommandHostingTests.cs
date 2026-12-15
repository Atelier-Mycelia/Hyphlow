using System.Collections.Generic;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers a Block holding legacy (MonoBehaviour) Commands and POCO Hyphommands together:
    /// keeping their order, ids and ownership, through edits and through serialization.
    /// </summary>
    public class BlockHyphommandHostingTests
    {
        private GameObject _fcHolder;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("BlockHyphommandHostingTests_Flowchart");
            _flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            if (_fcHolder != null)
            {
                UnityObj.DestroyImmediate(_fcHolder);
            }

            _fcHolder = null;
            _flowchart = null;
            _block = null;
        }

        private RecordingCommand AddLegacy(string label, int index = -1)
        {
            RecordingCommand cmd = _fcHolder.AddComponent<RecordingCommand>();
            cmd.label = label;
            _block.Insert(cmd, (sbyte)(index < 0 ? _block.CommandList.Count : index), false);
            return cmd;
        }

        private RecordingHyphommand AddPoco(string label, int index = -1)
        {
            var cmd = new RecordingHyphommand { label = label };
            _block.Insert(cmd, (sbyte)(index < 0 ? _block.CommandList.Count : index), false);
            return cmd;
        }

        private string Order()
        {
            var labels = new List<string>();
            for (int i = 0; i < _block.CommandList.Count; i++)
            {
                labels.Add(_block.CommandList[i].GetSummary());
            }

            return string.Join(",", labels);
        }

        [Test]
        public void MixedCommands_KeepTheOrderTheyWereInsertedIn()
        {
            AddLegacy("a");
            AddPoco("b");
            AddLegacy("c");
            AddPoco("d");
            AddPoco("e", index: 1);

            Assert.AreEqual("a,e,b,c,d", Order());
        }

        [Test]
        public void Hyphommand_GetsIdOwnerAndIndex()
        {
            AddLegacy("a");
            RecordingHyphommand poco = AddPoco("b");

            Assert.AreNotEqual(Block.InvalidId, poco.ItemId);
            Assert.AreSame(_block, poco.ParentBlock);
            Assert.AreEqual(1, poco.CommandIndex);
            Assert.IsTrue(_block.Contains(poco));
            Assert.AreSame(poco, _block.GetCommandWithId(poco.ItemId));
        }

        [Test]
        public void Remove_TakesOutAHyphommand_AndLeavesTheOrderIntact()
        {
            AddLegacy("a");
            RecordingHyphommand poco = AddPoco("b");
            AddLegacy("c");

            Assert.IsTrue(_block.Remove(poco));

            Assert.AreEqual("a,c", Order());
            Assert.IsFalse(_block.Contains(poco));
        }

        [Test]
        public void RemoveAllCommands_ClearsBothKinds()
        {
            AddLegacy("a");
            AddPoco("b");

            _block.RemoveAllCommands(false);

            Assert.AreEqual(0, _block.CommandList.Count);
        }

        [Test]
        public void ReplaceCommandAtIndex_SwapsAcrossKinds()
        {
            AddLegacy("a");
            AddLegacy("b");
            AddLegacy("c");

            _block.ReplaceCommandAtIndex(1, new RecordingHyphommand { label = "poco" });

            Assert.AreEqual("a,poco,c", Order());
        }

        [Test]
        public void SerializedData_ComesBackInTheSameOrder()
        {
            AddPoco("a");
            AddLegacy("b");
            AddPoco("c");
            AddLegacy("d");

            // Round trip through Unity's own serializer, like a scene save and load would
            var serialized = new SerializedObject(_block);
            serialized.Update();
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.AreEqual("a,b,c,d", Order());
            Assert.AreSame(_block, _block.CommandList[2].ParentBlock);
        }

        [Test]
        public void ClonedBlock_KeepsItsHyphommandsInOrder()
        {
            AddLegacy("a");
            AddPoco("b");
            AddLegacy("c");

            GameObject clone = UnityObj.Instantiate(_fcHolder);
            try
            {
                var clonedBlock = clone.GetComponent<Block>();
                var labels = new List<string>();
                for (int i = 0; i < clonedBlock.CommandList.Count; i++)
                {
                    labels.Add(clonedBlock.CommandList[i].GetSummary());
                }

                Assert.AreEqual("a,b,c", string.Join(",", labels));
                Assert.AreNotSame(_block.CommandList[1], clonedBlock.CommandList[1]);
            }
            finally
            {
                UnityObj.DestroyImmediate(clone);
            }
        }
    }
}
