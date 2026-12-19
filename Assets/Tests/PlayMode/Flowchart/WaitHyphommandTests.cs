using System.Collections;
using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartLifecycle
{
    public class WaitHyphommandTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            RecordingCommand.Log.Clear();
            _go = new GameObject("WaitHyphommandTests_Flowchart");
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
            Flowchart.ResetStaticsForTest();
        }

        private Wait AddWait(float seconds)
        {
            var wait = new Wait();
            FieldInfo field = typeof(Wait).GetField("_duration", BindingFlags.Instance | BindingFlags.NonPublic);
            ((FloatData)field.GetValue(wait)).Value = seconds;
            _block.Add(wait, triggerSignals: false);
            return wait;
        }

        [UnityTest]
        public IEnumerator Wait_HoldsTheNextCommandBackUntilItsDurationPasses()
        {
            AddWait(0.2f);
            _block.Add(new RecordingHyphommand { label = "after" }, triggerSignals: false);

            bool done = false;
            float start = Time.time;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);

            yield return null;
            Assert.IsEmpty(RecordingCommand.Log, "ran before the wait was over");

            while (!done)
            {
                yield return null;
            }

            Assert.GreaterOrEqual(Time.time - start, 0.2f);
            Assert.AreEqual("after", string.Join(",", RecordingCommand.Log));
        }

        [UnityTest]
        public IEnumerator StoppingTheBlock_CancelsTheWait()
        {
            AddWait(0.2f);
            _block.Add(new RecordingHyphommand { label = "after" }, triggerSignals: false);

            _flowchart.ExecuteBlock(_block, 0, null);
            yield return null;
            _block.Stop();
            yield return new WaitForSeconds(0.4f);

            Assert.IsEmpty(RecordingCommand.Log);
        }
    }
}
