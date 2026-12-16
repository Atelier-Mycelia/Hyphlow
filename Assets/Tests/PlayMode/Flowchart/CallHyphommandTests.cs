using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartLifecycle
{
    /// <summary>
    /// Covers the plain C# Call, Send Message and Wait For Input Action running in a Block.
    /// </summary>
    public class CallHyphommandTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private Block _block;
        private Block _target;

        private GameObject _otherGo;
        private Flowchart _other;

        [SetUp]
        public void SetUp()
        {
            RecordingCommand.Log.Clear();
            _go = new GameObject("CallHyphommandTests_Flowchart");
            _flowchart = _go.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "Caller";
            _target = _flowchart.CreateBlock(Vector2.zero) as Block;
            _target.BlockName = "Target";
        }

        [TearDown]
        public void TearDown()
        {
            if (_block != null && _block.IsExecuting)
            {
                _block.Stop();
            }

            UnityObj.DestroyImmediate(_go);
            UnityObj.DestroyImmediate(_otherGo);
            Flowchart.ResetStaticsForTest();
        }

        private static void Add(Block block, Hyphommand command)
        {
            block.Add(command, triggerSignals: false);
            block.UpdateIndentLevels();
        }

        private static void Say(Block block, string label) =>
            Add(block, new RecordingHyphommand { label = label });

        private static object Get(object target, string field)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            return target.GetType().GetField(field, flags).GetValue(target);
        }

        private static void Set(object target, string field, object value)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            target.GetType().GetField(field, flags).SetValue(target, value);
        }

        private Call MakeCall(CallMode mode, string startLabel = "")
        {
            var call = new Call();
            ((BlockReference)Get(call, "_targetBlockReference")).Block = _target;
            ((StringData)Get(call, "_startLabel")).Value = startLabel;
            Set(call, "_callMode", mode);
            return call;
        }

        // Runs the caller to its end, or gives up after a while so a hang shows up as a failure
        private IEnumerator Run(Block block)
        {
            bool done = false;
            _flowchart.ExecuteBlock(block, 0, () => done = true);
            for (int frame = 0; frame < 120 && !done; frame++)
            {
                yield return null;
            }
        }

        private static string Logged => string.Join(",", RecordingCommand.Log);

        [UnityTest]
        public IEnumerator Call_WaitUntilFinished_RunsTheTargetBeforeTheNextCommand()
        {
            Say(_target, "target");
            Add(_block, MakeCall(CallMode.WaitUntilFinished));
            Say(_block, "after");

            yield return Run(_block);

            Assert.AreEqual("target,after", Logged);
        }

        [UnityTest]
        public IEnumerator Call_Continue_DoesNotWaitForTheTarget()
        {
            Add(_target, new Wait());
            Set(_target.CommandList[0], "_duration", new FloatData(5f));
            Say(_target, "target");
            Add(_block, MakeCall(CallMode.Continue));
            Say(_block, "after");

            yield return Run(_block);

            Assert.AreEqual("after", Logged);
            _target.Stop();
        }

        [UnityTest]
        public IEnumerator Call_Stop_EndsTheCallerAfterCalling()
        {
            Say(_target, "target");
            Add(_block, MakeCall(CallMode.Stop));
            Say(_block, "after");

            yield return Run(_block);
            yield return null;

            Assert.AreEqual("target", Logged);
        }

        [UnityTest]
        public IEnumerator Call_StartLabel_BeginsAtThatLabel()
        {
            Say(_target, "skipped");
            var label = new Label();
            Set(label, "_key", new StringData("go"));
            Add(_target, label);
            Say(_target, "landed");
            Add(_block, MakeCall(CallMode.WaitUntilFinished, "go"));

            yield return Run(_block);

            Assert.AreEqual("landed", Logged);
        }

        [Test]
        public void Call_SummaryAndConnectedBlocksNameTheTarget()
        {
            Call call = MakeCall(CallMode.Continue);
            Add(_block, call);
            IList<IBlock> connected = new List<IBlock>();

            call.GetConnectedBlocks(ref connected);

            Assert.AreEqual("this.Target : Continue", call.GetSummary());
            Assert.AreSame(_target, connected[0]);
            Assert.IsTrue(call.MayCallBlock(_target));
            Assert.IsFalse(call.MayCallBlock(_block));
        }

        [UnityTest]
        public IEnumerator Call_ToARunningBlock_WarnsAndContinues()
        {
            Add(_target, new Wait());
            Set(_target.CommandList[0], "_duration", new FloatData(5f));
            _flowchart.ExecuteBlock(_target, 0, null);
            Add(_block, MakeCall(CallMode.WaitUntilFinished));
            Say(_block, "after");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("already running"));

            yield return Run(_block);

            Assert.AreEqual("after", Logged);
            _target.Stop();
        }

        [UnityTest]
        public IEnumerator SendMessage_RunsAMatchingMessageReceivedBlock()
        {
            var receiver = new MessageReceived();
            ((StringData)Get(receiver, "_message")).Value = "Ping";
            _target.EventHandler = receiver;
            Say(_target, "received");
            var send = new SendMessage();
            ((StringData)Get(send, "_message")).Value = "Ping";
            Add(_block, send);

            yield return Run(_block);
            yield return null;

            Assert.AreEqual("received", Logged);
        }

        [UnityTest]
        public IEnumerator SendMessage_OnlyReachesOtherFlowchartsWhenToldTo()
        {
            _otherGo = new GameObject("CallHyphommandTests_Other");
            _other = _otherGo.AddComponent<Flowchart>();
            var otherBlock = _other.CreateBlock(Vector2.zero) as Block;
            var receiver = new MessageReceived();
            ((StringData)Get(receiver, "_message")).Value = "Ping";
            otherBlock.EventHandler = receiver;
            Say(otherBlock, "other");

            var sameOnly = new SendMessage();
            ((StringData)Get(sameOnly, "_message")).Value = "Ping";
            Add(_block, sameOnly);
            yield return Run(_block);
            yield return null;
            Assert.AreEqual("", Logged, "A same-Flowchart message shouldn't leave the Flowchart");

            var everyone = new SendMessage();
            ((StringData)Get(everyone, "_message")).Value = "Ping";
            Set(everyone, "_messageTarget", MessageTarget.AllFlowcharts);
            _block.Remove(sameOnly);
            Add(_block, everyone);
            yield return Run(_block);
            yield return null;

            Assert.AreEqual("other", Logged);
        }

        [UnityTest]
        public IEnumerator SendMessage_WithoutAMessage_JustContinues()
        {
            Add(_block, new SendMessage());
            Say(_block, "after");

            yield return Run(_block);

            Assert.AreEqual("after", Logged);
        }

        [UnityTest]
        public IEnumerator WaitForInputAction_FinishesWhenTheDurationPasses()
        {
            Add(_block, MakeInputWait(0.05f));
            Say(_block, "after");

            yield return Run(_block);

            Assert.AreEqual("after", Logged);
        }

        [UnityTest]
        public IEnumerator WaitForInputAction_FinishesEarlyWhenTheActionIsPerformed()
        {
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputAction action = asset.AddActionMap("Test").AddAction("Wake", binding: "<Keyboard>/space");
            WaitForInputAction wait = MakeInputWait(30f);
            var reference = InputActionReference.Create(action);
            var refs = (List<ObjectData>)Get(wait, "_inputActionRefs");
            refs[0].Value = reference;
            Add(_block, wait);
            Say(_block, "after");

            bool done = false;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);
            yield return null;
            Assert.IsFalse(done, "It shouldn't finish before the input");

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            InputSystem.Update();
            for (int frame = 0; frame < 10 && !done; frame++)
            {
                yield return null;
            }

            InputSystem.RemoveDevice(keyboard);
            UnityObj.DestroyImmediate(reference);
            UnityObj.DestroyImmediate(asset);
            Assert.IsTrue(done);
            Assert.AreEqual("after", Logged);
        }

        private static WaitForInputAction MakeInputWait(float seconds)
        {
            var wait = new WaitForInputAction();
            ((FloatData)Get(wait, "_duration")).Value = seconds;
            return wait;
        }
    }
}
