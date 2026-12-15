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
    /// <summary>
    /// Covers the plain C# Ifs, loops and their Else/End/Break companions running in a Block.
    /// </summary>
    public class ConditionHyphommandTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            RecordingCommand.Log.Clear();
            _go = new GameObject("ConditionHyphommandTests_Flowchart");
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

        private void Add(Hyphommand command)
        {
            _block.Add(command, triggerSignals: false);
            _block.UpdateIndentLevels();
        }

        private void Say(string label) => Add(new RecordingHyphommand { label = label });
        private void If(bool result) => Add(new ScriptedIfHyphommand { result = result });
        private void ElseIf(bool result) => Add(new ScriptedElseIfHyphommand { result = result });
        private void Else() => Add(new Else());
        private void End() => Add(new End());

        private IEnumerator Run()
        {
            bool done = false;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);
            while (!done)
            {
                yield return null;
            }
        }

        private static string Ran() => string.Join(",", RecordingCommand.Log);

        [UnityTest]
        public IEnumerator If_True_RunsItsBodyAndSkipsTheElse()
        {
            If(true); Say("a"); Else(); Say("b"); End(); Say("c");

            yield return Run();

            Assert.AreEqual("a,c", Ran());
        }

        [UnityTest]
        public IEnumerator If_False_RunsTheElse()
        {
            If(false); Say("a"); Else(); Say("b"); End(); Say("c");

            yield return Run();

            Assert.AreEqual("b,c", Ran());
        }

        [UnityTest]
        public IEnumerator If_False_WithoutElse_JumpsPastTheEnd()
        {
            If(false); Say("a"); End(); Say("c");

            yield return Run();

            Assert.AreEqual("c", Ran());
        }

        [UnityTest]
        public IEnumerator ElseIf_RunsWhenTheIfFailedAndItPasses()
        {
            If(false); Say("a"); ElseIf(true); Say("b"); Else(); Say("c"); End(); Say("d");

            yield return Run();

            Assert.AreEqual("b,d", Ran());
        }

        [UnityTest]
        public IEnumerator ElseIf_IsSkippedWhenTheIfAlreadyRan()
        {
            If(true); Say("a"); ElseIf(true); Say("b"); End(); Say("c");

            yield return Run();

            Assert.AreEqual("a,c", Ran());
        }

        [UnityTest]
        public IEnumerator Else_FollowsWhenEveryElseIfFails()
        {
            If(false); Say("a"); ElseIf(false); Say("b"); Else(); Say("c"); End(); Say("d");

            yield return Run();

            Assert.AreEqual("c,d", Ran());
        }

        [UnityTest]
        public IEnumerator Comments_BetweenTheBranchesDontConfuseTheJump()
        {
            If(false); Say("a"); Add(new Comment()); Else(); Say("b"); End();

            yield return Run();

            Assert.AreEqual("b", Ran());
        }

        [UnityTest]
        public IEnumerator Comment_IsSkippedWhenRunning()
        {
            Add(new Comment());
            Say("a");

            yield return Run();

            Assert.AreEqual("a", Ran());
        }

        [UnityTest]
        public IEnumerator While_LoopsUntilItsConditionFails()
        {
            Add(new ScriptedWhileHyphommand { times = 3 }); Say("a"); End(); Say("c");

            yield return Run();

            Assert.AreEqual("a,a,a,c", Ran());
        }

        [UnityTest]
        public IEnumerator Break_LeavesTheEnclosingLoop()
        {
            Add(new ScriptedWhileHyphommand { times = 10 });
            Say("a");
            If(true); Add(new Break()); End();
            End();
            Say("c");

            yield return Run();

            Assert.AreEqual("a,c", Ran());
        }

        [UnityTest]
        public IEnumerator LoopRange_CountsFromStartToEndExclusive()
        {
            var loop = new LoopRange();
            SetData(loop, "_startingValue", 0);
            SetData(loop, "_endValue", 3);
            Add(loop); Say("a"); End(); Say("c");

            yield return Run();

            Assert.AreEqual("a,a,a,c", Ran());
            Assert.AreEqual(3, GetData(loop, "_counter"));
        }

        [UnityTest]
        public IEnumerator LoopRange_CountsDownWhenTheEndIsBelowTheStart()
        {
            var loop = new LoopRange();
            SetData(loop, "_startingValue", 3);
            SetData(loop, "_endValue", 0);
            Add(loop); Say("a"); End();

            yield return Run();

            Assert.AreEqual("a,a,a", Ran());
        }

        [UnityTest]
        public IEnumerator Label_BetweenTheBranchesDoesntConfuseTheJump()
        {
            If(false); Say("a"); Add(new Label()); Else(); Say("b"); End();

            yield return Run();

            Assert.AreEqual("b", Ran());
        }

        [Test]
        public void Block_FindsAHyphommandLabelByKey()
        {
            Say("a");
            Add(new Label { Key = "target" });

            Assert.AreEqual(1, _block.GetLabelIndex("target"));
        }

        [UnityTest]
        public IEnumerator If_WithoutAVariable_LogsAnErrorAndContinues()
        {
            Add(new If());
            Say("a");

            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("missing required properties"));
            yield return Run();

            Assert.AreEqual("a", Ran());
        }

        private static IntegerData DataOf(object command, string field)
        {
            FieldInfo info = typeof(LoopRange).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            return (IntegerData)info.GetValue(command);
        }

        private static void SetData(object command, string field, int value) => DataOf(command, field).Value = value;

        private static int GetData(object command, string field) => DataOf(command, field).Value;
    }
}
