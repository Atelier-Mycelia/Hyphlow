using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartLifecycle
{
    /// <summary>
    /// Covers the plain C# Debug, Assert, SetActive and Destroy Commands running in a Block.
    /// </summary>
    public class ScriptingHyphommandTests
    {
        private GameObject _go;
        private GameObject _target;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("ScriptingHyphommandTests_Flowchart");
            _target = new GameObject("ScriptingHyphommandTests_Target");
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
            if (_target != null)
            {
                UnityObj.DestroyImmediate(_target);
            }

            Flowchart.ResetStaticsForTest();
        }

        private void Add(Hyphommand command)
        {
            _block.Add(command, triggerSignals: false);
            _block.UpdateIndentLevels();
        }

        private IEnumerator Run()
        {
            bool done = false;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);
            for (int frame = 0; frame < 120 && !done; frame++)
            {
                yield return null;
            }

            Assert.IsTrue(done, "The Block never finished.");
        }

        private static void Set(object target, string field, object value)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            target.GetType().GetField(field, flags).SetValue(target, value);
        }

        [UnityTest]
        public IEnumerator DebugLog_WritesItsMessageWithVariablesSubstituted()
        {
            _flowchart.AddNewVariableOfContentType<string>("who", "world");
            var log = new DebugLog();
            Set(log, "_logType", DebugLogType.Warning);
            Set(log, "_logMessage", new StringDataMulti("Hello {$who}"));
            Add(log);

            LogAssert.Expect(LogType.Warning, "Hello world");
            yield return Run();
        }

        [UnityTest]
        public IEnumerator DebugLog_ReportsASubstitutedVariableAsReferenced()
        {
            Muscariable who = _flowchart.AddNewVariableOfContentType<string>("who", "world");
            var log = new DebugLog();
            Set(log, "_logMessage", new StringDataMulti("Hello {$who}"));
            Add(log);

            Assert.IsTrue(log.HasReference(who));
            yield break;
        }

        [UnityTest]
        public IEnumerator DebugBreak_WhenDisabled_ContinuesWithoutBreaking()
        {
            var debugBreak = new DebugBreak();
            Set(debugBreak, "_breakEnabled", new BooleanData(false));
            Add(debugBreak);

            yield return Run();
        }

        [UnityTest]
        public IEnumerator AssertCommand_WithEqualValues_Continues()
        {
            Muscariable first = _flowchart.AddNewVariableOfContentType<int>("first", 3);
            Muscariable second = _flowchart.AddNewVariableOfContentType<int>("second", 3);
            var assertion = new AssertCommand();
            Set(assertion, "_a", new VariableReference { Variable = first });
            Set(assertion, "_b", new VariableReference { Variable = second });
            Add(assertion);

            yield return Run();
        }

        [Test]
        public void AssertCommand_WithDifferentValues_FailsTheAssertion()
        {
            Muscariable first = _flowchart.AddNewVariableOfContentType<int>("first", 3);
            Muscariable second = _flowchart.AddNewVariableOfContentType<int>("second", 4);
            var assertion = new AssertCommand();
            Set(assertion, "_a", new VariableReference { Variable = first });
            Set(assertion, "_b", new VariableReference { Variable = second });
            Add(assertion);

            // The test runner makes failed assertions throw; in a build they only log
            Assert.Throws<UnityEngine.Assertions.AssertionException>(() => assertion.OnEnter());
        }

        [UnityTest]
        public IEnumerator AssertCommand_WithoutVariables_LogsAnErrorAndContinues()
        {
            Add(new AssertCommand());

            LogAssert.Expect(LogType.Error, new Regex("needs both variables"));
            yield return Run();
        }

        [UnityTest]
        public IEnumerator SetActive_TogglesTheTarget()
        {
            var setActive = new SetActive();
            Set(setActive, "_targetGameObject", new GameObjectData(_target));
            Set(setActive, "_activeState", new BooleanData(false));
            Add(setActive);

            yield return Run();

            Assert.IsFalse(_target.activeSelf);
        }

        [UnityTest]
        public IEnumerator Destroy_RemovesTheTarget()
        {
            var destroy = new Destroy();
            Set(destroy, "_targetGameObject", new GameObjectData(_target));
            Add(destroy);

            yield return Run();
            yield return null;

            Assert.IsTrue(_target == null);
        }

        [UnityTest]
        public IEnumerator Destroy_WithADelay_WaitsBeforeRemovingTheTarget()
        {
            var destroy = new Destroy();
            Set(destroy, "_targetGameObject", new GameObjectData(_target));
            Set(destroy, "_destroyInXSeconds", new FloatData(0.3f));
            Add(destroy);

            yield return Run();
            Assert.IsTrue(_target != null, "Destroyed before the delay passed");

            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(_target == null);
        }

        [UnityTest]
        public IEnumerator Destroy_WithoutATarget_Continues()
        {
            Add(new Destroy());

            yield return Run();
        }
    }
}
