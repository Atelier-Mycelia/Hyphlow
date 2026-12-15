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
    /// Covers the plain C# Set Variable, Random Integer, Random Float and Reset running in a Block.
    /// </summary>
    public class VariableHyphommandTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            RecordingCommand.Log.Clear();
            _go = new GameObject("VariableHyphommandTests_Flowchart");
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

        private IEnumerator Run()
        {
            bool done = false;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);
            while (!done)
            {
                yield return null;
            }
        }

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

        private SetVariable SetCommand<T>(IVariable variable, SetOperator op, T value)
        {
            var command = new SetVariable();
            var pair = (AnyVariableAndDataPair)Get(command, "_anyVar");
            pair.LhsVariable = variable;
            pair.Data.SetFor(variable.GetType(), variable.ContentType);
            pair.Data.BoxedValue = value;
            Set(command, "_setOperator", op);
            return command;
        }

        [UnityTest]
        public IEnumerator SetVariable_AssignsTheValue()
        {
            var variable = (IVariable<int>)_flowchart.AddNewVariableOfContentType<int>("score", 0);
            Add(SetCommand(variable, SetOperator.Assign, 5));

            yield return Run();

            Assert.AreEqual(5, variable.Value);
        }

        [UnityTest]
        public IEnumerator SetVariable_AppliesArithmetic()
        {
            var variable = (IVariable<int>)_flowchart.AddNewVariableOfContentType<int>("score", 4);
            Add(SetCommand(variable, SetOperator.Add, 3));

            yield return Run();

            Assert.AreEqual(7, variable.Value);
        }

        [UnityTest]
        public IEnumerator SetVariable_WithoutAVariable_JustContinues()
        {
            Add(new SetVariable());
            Add(new RecordingHyphommand { label = "after" });

            yield return Run();

            Assert.AreEqual("after", string.Join(",", RecordingCommand.Log));
        }

        [Test]
        public void SetVariable_SummaryNamesTheVariableAndTheValue()
        {
            var variable = _flowchart.AddNewVariableOfContentType<int>("score", 0);
            variable.Key = "score";
            SetVariable command = SetCommand(variable, SetOperator.Assign, 5);
            Add(command);

            Assert.AreEqual("score = 5", command.GetSummary());
        }

        [UnityTest]
        public IEnumerator RandomInteger_PicksFromTheRange()
        {
            var variable = (IVariable<int>)_flowchart.AddNewVariableOfContentType<int>("roll", 0);
            var command = new RandomInteger();
            ((VariableReference)Get(command, "_variable")).Variable = variable;
            ((IntegerData)Get(command, "_minValue")).Value = 3;
            ((IntegerData)Get(command, "_maxValue")).Value = 6;
            Add(command);

            yield return Run();

            Assert.That(variable.Value, Is.InRange(3, 5));
        }

        [UnityTest]
        public IEnumerator RandomFloat_PicksFromTheRange()
        {
            var variable = (IVariable<float>)_flowchart.AddNewVariableOfContentType<float>("roll", 0f);
            var command = new RandomFloat();
            ((VariableReference)Get(command, "_variable")).Variable = variable;
            ((FloatData)Get(command, "_minValue")).Value = 1f;
            ((FloatData)Get(command, "_maxValue")).Value = 2f;
            Add(command);

            yield return Run();

            Assert.That(variable.Value, Is.InRange(1f, 2f));
        }

        [UnityTest]
        public IEnumerator Random_WithoutAVariable_JustContinues()
        {
            Add(new RandomInteger());
            Add(new RandomFloat());
            Add(new RecordingHyphommand { label = "after" });

            yield return Run();

            Assert.AreEqual("after", string.Join(",", RecordingCommand.Log));
        }

        [UnityTest]
        public IEnumerator Reset_PutsVariablesBack()
        {
            var variable = (IVariable<int>)_flowchart.AddNewVariableOfContentType<int>("score", 2);
            variable.Value = 9;
            Add(new Reset());

            yield return Run();

            Assert.AreEqual(2, variable.Value);
        }
    }
}
