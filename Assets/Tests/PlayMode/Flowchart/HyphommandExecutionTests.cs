using System.Collections;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartLifecycle
{
    /// <summary>
    /// Covers a Block running POCO Hyphommands, alone and mixed with legacy Commands.
    /// </summary>
    public class HyphommandExecutionTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            RecordingCommand.Log.Clear();
            _go = new GameObject("HyphommandExecutionTests_Flowchart");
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
            _go = null;
            _flowchart = null;
            _block = null;
            Flowchart.ResetStaticsForTest();
        }

        private void AddLegacy(string label)
        {
            var cmd = _go.AddComponent<RecordingCommand>();
            cmd.label = label;
            _block.Add(cmd, triggerSignals: false);
        }

        private void AddPoco(string label)
        {
            _block.Add(new RecordingHyphommand { label = label }, triggerSignals: false);
        }

        [UnityTest]
        public IEnumerator MixedCommands_RunInTheirListedOrder()
        {
            AddPoco("a");
            AddLegacy("b");
            AddPoco("c");

            bool done = false;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);
            while (!done)
            {
                yield return null;
            }

            Assert.AreEqual("a,b,c", string.Join(",", RecordingCommand.Log));
        }

        [UnityTest]
        public IEnumerator DisabledHyphommand_IsSkipped()
        {
            AddPoco("a");
            AddPoco("b");
            AddPoco("c");
            _block.CommandList[1].Enabled = false;

            bool done = false;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);
            while (!done)
            {
                yield return null;
            }

            Assert.AreEqual("a,c", string.Join(",", RecordingCommand.Log));
        }

        [UnityTest]
        public IEnumerator Hyphommand_RaisesExecEndedOnceWhenItContinues()
        {
            AddPoco("a");
            int ended = 0;
            _block.CommandList[0].ExecEnded += _ => ended++;

            bool done = false;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);
            while (!done)
            {
                yield return null;
            }

            Assert.AreEqual(1, ended);
        }
    }
}
