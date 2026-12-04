using System;
using AtMycelia;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers the Hyphandlers driven by TickSignals. The signals are raised by hand, and
    /// ExecuteBlock is only counted, so that nothing here depends on play mode.
    /// </summary>
    public class TickHyphandlerTests
    {
        private GameObject _fcHolder;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("TickHyphandlerTests_Flowchart");
            _flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
        }

        private static void RaiseAllTicks()
        {
            TickSignals.Updated.Invoke();
            TickSignals.FixedUpdated.Invoke();
            TickSignals.LateUpdated.Invoke();
        }

        [TestCase(UpdateTick.UpdateMessageFlags.Update, 1)]
        [TestCase(UpdateTick.UpdateMessageFlags.FixedUpdate | UpdateTick.UpdateMessageFlags.LateUpdate, 2)]
        public void UpdateTick_ExecutesOncePerChosenMessage(UpdateTick.UpdateMessageFlags fireOn, int expected)
        {
            var handler = new TestUpdateTick { FireOn = fireOn };
            _block.EventHandler = handler;

            RaiseAllTicks();

            Assert.AreEqual(expected, handler.Executions);
        }

        [Test]
        public void UpdateTick_StopsWhileBlockIsDisabled_AndDoesNotDoubleUpAfter()
        {
            var handler = new TestUpdateTick();
            _block.EventHandler = handler;

            _block.enabled = false;
            RaiseAllTicks();
            Assert.AreEqual(0, handler.Executions);

            _block.enabled = true;
            RaiseAllTicks();
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void UpdateTick_StaysQuietWhileFlowchartIsDisabled()
        {
            var handler = new TestUpdateTick();
            _block.EventHandler = handler;

            _flowchart.enabled = false;
            RaiseAllTicks();

            Assert.AreEqual(0, handler.Executions);
        }

        [Test]
        public void UpdateTick_RemovedDuringATick_DoesNotExecute()
        {
            var handler = new TestUpdateTick();
            void RemoveHandler() => _block.EventHandler = null;
            TickSignals.Updated += RemoveHandler;
            try
            {
                _block.EventHandler = handler;

                TickSignals.Updated.Invoke();

                Assert.AreEqual(0, handler.Executions);
            }
            finally
            {
                TickSignals.Updated -= RemoveHandler;
            }
        }

        [Test]
        public void KeyPressed_ExecutesOnlyOnTicksWhereTheKeyIsActive()
        {
            var handler = new TestKeyPressed();
            _block.EventHandler = handler;

            TickSignals.Updated.Invoke();
            handler.Pressed = true;
            TickSignals.Updated.Invoke();

            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void KeyPressed_RemovingHandler_Unsubscribes()
        {
            var handler = new TestKeyPressed { Pressed = true };
            _block.EventHandler = handler;

            _block.EventHandler = null;
            TickSignals.Updated.Invoke();

            Assert.AreEqual(0, handler.Executions);
        }
    }

    [EventHandlerInfo("TestOnly", "Test Update Tick", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class TestUpdateTick : UpdateTick
    {
        [NonSerialized] public int Executions;

        protected override bool SetSubsOnlyInRuntime => false;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }

    [EventHandlerInfo("TestOnly", "Test Key Pressed", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class TestKeyPressed : KeyPressed
    {
        [NonSerialized] public int Executions;
        [NonSerialized] public bool Pressed;

        protected override bool SetSubsOnlyInRuntime => false;

        protected override bool IsKeyActive() => Pressed;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }
}
