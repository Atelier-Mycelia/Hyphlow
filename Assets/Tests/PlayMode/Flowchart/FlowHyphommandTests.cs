using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartLifecycle
{
    /// <summary>
    /// Covers the plain C# Jump, Wait Frames and the Stop family running in a Block.
    /// </summary>
    public class FlowHyphommandTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private Block _block;

        private GameObject _otherGo;
        private Flowchart _other;
        private Block _otherBlock;

        [SetUp]
        public void SetUp()
        {
            RecordingCommand.Log.Clear();
            _go = new GameObject("FlowHyphommandTests_Flowchart");
            _flowchart = _go.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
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

        private void Add(Block block, Hyphommand command)
        {
            block.Add(command, triggerSignals: false);
            block.UpdateIndentLevels();
        }

        private void Say(string label) => Add(_block, new RecordingHyphommand { label = label });

        private static void SetField(object target, string field, object value)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            FieldInfo info = target.GetType().GetField(field, flags);
            info.SetValue(target, value);
        }

        private static void SetText(object target, string field, string text)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var data = (StringData)target.GetType().GetField(field, flags).GetValue(target);
            data.Value = text;
        }

        private IEnumerator Run()
        {
            bool done = false;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);
            while (!done)
            {
                yield return null;
            }
        }

        // A second Flowchart whose only Block is stuck waiting, to have something to stop
        private void MakeWaitingFlowchart()
        {
            _otherGo = new GameObject("FlowHyphommandTests_Other");
            _other = _otherGo.AddComponent<Flowchart>();
            _otherBlock = _other.CreateBlock(Vector2.zero) as Block;
            _otherBlock.BlockName = "Waiting";

            var wait = new Wait();
            var duration = (FloatData)typeof(Wait)
                .GetField("_duration", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(wait);
            duration.Value = 30f;
            Add(_otherBlock, wait);
            Add(_otherBlock, new RecordingHyphommand { label = "late" });
            _other.ExecuteBlock(_otherBlock, 0, null);
        }

        private static string Ran() => string.Join(",", RecordingCommand.Log);

        [UnityTest]
        public IEnumerator Stop_EndsTheBlockThere()
        {
            Say("a");
            Add(_block, new Stop());
            Say("b");

            yield return Run();

            Assert.AreEqual("a", Ran());
        }

        [UnityTest]
        public IEnumerator Jump_GoesToTheCommandAfterAHyphommandLabel()
        {
            var jump = new Jump();
            SetText(jump, "_targetLabel", "there");
            Add(_block, jump);
            Say("skipped");
            Add(_block, new Label { Key = "there" });
            Say("after");

            yield return Run();

            Assert.AreEqual("after", Ran());
        }

        [UnityTest]
        public IEnumerator Jump_GoesToTheCommandAfterALegacyLabel()
        {
            var jump = new Jump();
            SetText(jump, "_targetLabel", "there");
            Add(_block, jump);
            Say("skipped");
            var label = _go.AddComponent<AtMycelia.Hyphlow.Legacy.Label>();
            label.Key = "there";
            _block.Add(label, triggerSignals: false);
            Say("after");

            yield return Run();

            Assert.AreEqual("after", Ran());
        }

        [UnityTest]
        public IEnumerator Jump_WithAnUnknownLabel_WarnsAndContinues()
        {
            var jump = new Jump();
            SetText(jump, "_targetLabel", "nowhere");
            Add(_block, jump);
            Say("next");

            LogAssert.Expect(LogType.Warning, "Label not found: nowhere");
            yield return Run();

            Assert.AreEqual("next", Ran());
        }

        [UnityTest]
        public IEnumerator WaitFrames_HoldsTheNextCommandBackForThatManyFrames()
        {
            var wait = new WaitFrames();
            ((IntegerData)typeof(WaitFrames)
                .GetField("_frameCount", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(wait)).Value = 3;
            Add(_block, wait);
            Say("after");

            int startFrame = Time.frameCount;
            yield return Run();

            Assert.GreaterOrEqual(Time.frameCount - startFrame, 3);
            Assert.AreEqual("after", Ran());
        }

        [UnityTest]
        public IEnumerator WaitFrames_StoppingTheBlockCancelsIt()
        {
            var wait = new WaitFrames();
            ((IntegerData)typeof(WaitFrames)
                .GetField("_frameCount", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(wait)).Value = 5;
            Add(_block, wait);
            Say("after");

            _flowchart.ExecuteBlock(_block, 0, null);
            yield return null;
            _block.Stop();
            yield return null; yield return null; yield return null; yield return null; yield return null; yield return null;

            Assert.IsEmpty(RecordingCommand.Log);
        }

        [UnityTest]
        public IEnumerator StopBlock_StopsTheNamedBlockAndContinues()
        {
            MakeWaitingFlowchart();
            var stopBlock = new StopBlock();
            SetField(stopBlock, "_flowchart", _other);
            SetText(stopBlock, "_blockName", "Waiting");
            Add(_block, stopBlock);
            Say("after");

            yield return null;
            Assert.IsTrue(_otherBlock.IsExecuting, "the other Block should be waiting");
            yield return Run();

            Assert.IsFalse(_otherBlock.IsExecuting);
            Assert.AreEqual("after", Ran());
        }

        [UnityTest]
        public IEnumerator StopBlock_WithAnUnknownName_JustContinues()
        {
            var stopBlock = new StopBlock();
            SetText(stopBlock, "_blockName", "NoSuchBlock");
            Add(_block, stopBlock);
            Say("after");

            yield return Run();

            Assert.AreEqual("after", Ran());
        }

        [UnityTest]
        public IEnumerator StopFlowchart_StopsEveryBlockInTheTargets()
        {
            MakeWaitingFlowchart();
            var stopFlowchart = new StopFlowchart();
            SetField(stopFlowchart, "_targetFlowcharts", new List<Flowchart> { _other });
            Add(_block, stopFlowchart);
            Say("after");

            yield return null;
            yield return Run();

            Assert.IsFalse(_otherBlock.IsExecuting);
            Assert.AreEqual("after", Ran());
        }

        [UnityTest]
        public IEnumerator StopAllFlowcharts_StopsTheOthersAndSparesAnException()
        {
            MakeWaitingFlowchart();
            var stopAll = new StopAllFlowcharts();
            SetField(stopAll, "_exceptions", new[] { new GameObjectData(_go) });
            Add(_block, stopAll);
            Say("after");

            yield return null;
            yield return Run();

            Assert.IsFalse(_otherBlock.IsExecuting);
            Assert.AreEqual("after", Ran());
        }
    }
}
