using System;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers the Animator Hyphandler by sending the OnAnimator* messages to the watched
    /// object (real ones need a playing Animator with IK enabled). ExecuteBlock is only counted.
    /// </summary>
    public class AnimatorStateHyphandlerTests
    {
        private GameObject _fcHolder;
        private GameObject _other;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("AnimatorStateHyphandlerTests_Flowchart");
            Flowchart flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
            _other = new GameObject("AnimatorStateHyphandlerTests_Other");
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
            UnityObj.DestroyImmediate(_other);
        }

        // The cast matters: a literal 0 would pick SendMessage's SendMessageOptions overload
        private void SendIK(int layer)
        {
            _fcHolder.SendMessage("OnAnimatorIK", (object)layer);
        }

        [Test]
        public void RespondsOnlyToTheChosenMessages()
        {
            var handler = new CountingAnimatorState
            {
                FireOn = AnimatorState.AnimatorMessageFlags.OnAnimatorMove
            };
            _block.EventHandler = handler;

            SendIK(1);
            Assert.AreEqual(0, handler.Executions);

            _fcHolder.SendMessage("OnAnimatorMove");
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void IK_OnlyRespondsToTheChosenLayer()
        {
            var handler = new CountingAnimatorState
            {
                FireOn = AnimatorState.AnimatorMessageFlags.OnAnimatorIK,
                IkLayer = 2
            };
            _block.EventHandler = handler;

            SendIK(1);
            Assert.AreEqual(0, handler.Executions);

            SendIK(2);
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void IK_NegativeLayer_RespondsToAll()
        {
            var handler = new CountingAnimatorState
            {
                FireOn = AnimatorState.AnimatorMessageFlags.OnAnimatorIK,
                IkLayer = -1
            };
            _block.EventHandler = handler;

            SendIK(0);
            SendIK(3);

            Assert.AreEqual(2, handler.Executions);
        }

        [Test]
        public void WatchesTheTargetObject_WhenOneIsSet()
        {
            var handler = new CountingAnimatorState();
            handler.ToWatch.SetFor(typeof(GameObject));
            handler.ToWatch.BoxedValue = _other;
            _block.EventHandler = handler;

            _fcHolder.SendMessage("OnAnimatorMove", SendMessageOptions.DontRequireReceiver);
            Assert.AreEqual(0, handler.Executions);

            _other.SendMessage("OnAnimatorMove");
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void RemovedHandler_Unsubscribes()
        {
            var handler = new CountingAnimatorState();
            _block.EventHandler = handler;

            _block.EventHandler = null;
            _fcHolder.SendMessage("OnAnimatorMove");

            Assert.AreEqual(0, handler.Executions);
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Animator State", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingAnimatorState : AnimatorState
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }
}
