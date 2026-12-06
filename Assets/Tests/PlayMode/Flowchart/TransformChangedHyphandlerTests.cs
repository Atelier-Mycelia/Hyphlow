using System;
using AtMycelia.Events;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers the Transform Hyphandler against real hierarchy changes. ExecuteBlock is only
    /// counted.
    /// </summary>
    public class TransformChangedHyphandlerTests
    {
        private GameObject _fcHolder;
        private GameObject _other;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("TransformChangedHyphandlerTests_Flowchart");
            Flowchart flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
            _other = new GameObject("TransformChangedHyphandlerTests_Other");
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
            UnityObj.DestroyImmediate(_other);
        }

        [Test]
        public void RespondsToTheFlowchartObjectsChildren_AndParent()
        {
            var handler = new CountingTransformChanged();
            _block.EventHandler = handler;

            _other.transform.SetParent(_fcHolder.transform);
            Assert.AreEqual(1, handler.Executions, "Gaining a child");

            var newParent = new GameObject("TransformChangedHyphandlerTests_Parent");
            try
            {
                _fcHolder.transform.SetParent(newParent.transform);
                Assert.AreEqual(2, handler.Executions, "Getting a parent");
            }
            finally
            {
                _fcHolder.transform.SetParent(null);
                UnityObj.DestroyImmediate(newParent);
            }
        }

        [Test]
        public void RespondsOnlyToTheChosenMessages()
        {
            var handler = new CountingTransformChanged
            {
                FireOn = TransformChanged.TransformMessageFlags.OnTransformParentChanged
            };
            _block.EventHandler = handler;

            _other.transform.SetParent(_fcHolder.transform);
            Assert.AreEqual(0, handler.Executions, "Children changes aren't chosen");

            var newParent = new GameObject("TransformChangedHyphandlerTests_Parent");
            try
            {
                _fcHolder.transform.SetParent(newParent.transform);
                Assert.AreEqual(1, handler.Executions);
            }
            finally
            {
                _fcHolder.transform.SetParent(null);
                UnityObj.DestroyImmediate(newParent);
            }
        }

        [Test]
        public void WatchesTheTargetObject_WhenOneIsSet()
        {
            var handler = new CountingTransformChanged();
            handler.ToWatch.SetFor(typeof(GameObject));
            handler.ToWatch.BoxedValue = _other;
            _block.EventHandler = handler;

            var child = new GameObject("TransformChangedHyphandlerTests_Child");
            try
            {
                child.transform.SetParent(_fcHolder.transform);
                Assert.AreEqual(0, handler.Executions, "The Flowchart object isn't watched");

                child.transform.SetParent(_other.transform);
                Assert.AreEqual(1, handler.Executions);
            }
            finally
            {
                UnityObj.DestroyImmediate(child);
            }
        }

        [Test]
        public void RemovedHandler_Unsubscribes()
        {
            var handler = new CountingTransformChanged();
            _block.EventHandler = handler;

            _block.EventHandler = null;
            _other.transform.SetParent(_fcHolder.transform);

            Assert.AreEqual(0, handler.Executions);
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Transform Changed", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingTransformChanged : TransformChanged
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }
}
