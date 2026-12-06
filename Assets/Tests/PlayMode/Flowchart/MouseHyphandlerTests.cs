using System;
using AtMycelia.Events;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers the Mouse Hyphandler by sending the OnMouse* messages to the watched object
    /// (Unity only sends them for a collider under a real cursor). ExecuteBlock is only counted.
    /// </summary>
    public class MouseHyphandlerTests
    {
        private GameObject _fcHolder;
        private GameObject _target;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("MouseHyphandlerTests_Flowchart");
            Flowchart flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
            _target = new GameObject("MouseHyphandlerTests_Target");
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
            UnityObj.DestroyImmediate(_target);
        }

        // A watched target leaves the other object without a notifier to receive anything
        private static void Send(GameObject target, string message)
        {
            target.SendMessage(message, SendMessageOptions.DontRequireReceiver);
        }

        private static void Watch(CountingMouse handler, GameObject target)
        {
            handler.ToWatch.SetFor(typeof(GameObject));
            handler.ToWatch.BoxedValue = target;
        }

        [Test]
        public void RespondsOnlyToTheChosenMessages()
        {
            var handler = new CountingMouse
            {
                FireOn = Mouse.MouseMessageFlags.OnMouseDown | Mouse.MouseMessageFlags.OnMouseUp
            };
            _block.EventHandler = handler;

            foreach (string message in new[] { "OnMouseDown", "OnMouseDrag", "OnMouseEnter",
                "OnMouseExit", "OnMouseOver", "OnMouseUp", "OnMouseUpAsButton" })
            {
                Send(_fcHolder, message);
            }

            Assert.AreEqual(2, handler.Executions);
        }

        [Test]
        public void WatchesTheFlowchartObject_ByDefault()
        {
            var handler = new CountingMouse();
            _block.EventHandler = handler;

            Assert.IsNotNull(_fcHolder.GetComponent<MouseEventNotifier>());
            Send(_fcHolder, "OnMouseUpAsButton");

            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void WatchesTheTargetObject_WhenOneIsSet()
        {
            var handler = new CountingMouse();
            Watch(handler, _target);
            _block.EventHandler = handler;

            Send(_fcHolder, "OnMouseUpAsButton");
            Assert.AreEqual(0, handler.Executions);

            Send(_target, "OnMouseUpAsButton");
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void RefreshSubscription_MovesToTheNewTarget()
        {
            var handler = new CountingMouse();
            _block.EventHandler = handler;

            Watch(handler, _target);
            handler.RefreshSubscription();

            Send(_fcHolder, "OnMouseUpAsButton");
            Assert.AreEqual(0, handler.Executions, "Should have let go of the old object");

            Send(_target, "OnMouseUpAsButton");
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void RemovedHandler_Unsubscribes()
        {
            var handler = new CountingMouse();
            _block.EventHandler = handler;

            _block.EventHandler = null;
            Send(_fcHolder, "OnMouseUpAsButton");

            Assert.AreEqual(0, handler.Executions);
        }

        [Test]
        public void DisabledFlowchart_DoesNotRespond()
        {
            var handler = new CountingMouse();
            _block.EventHandler = handler;
            var notifier = _fcHolder.GetComponent<MouseEventNotifier>();

            _fcHolder.GetComponent<Flowchart>().enabled = false;
            // Straight to the notifier, as a disabled Flowchart doesn't stop it from getting them
            Send(notifier.gameObject, "OnMouseUpAsButton");

            Assert.AreEqual(0, handler.Executions);
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Mouse", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingMouse : Mouse
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }
}
