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
        public IEnumerator FromString_ParsesIntoAnIntegerAndAFloat()
        {
            var source = _flowchart.AddNewVariableOfContentType<string>("text", "");
            source.BoxedValue = "7.9";
            var whole = (IVariable<int>)_flowchart.AddNewVariableOfContentType<int>("whole", 0);
            var fraction = (IVariable<float>)_flowchart.AddNewVariableOfContentType<float>("fraction", 0f);
            AddFromString(source, whole);
            AddFromString(source, fraction);

            yield return Run();

            Assert.AreEqual(7, whole.Value);
            Assert.AreEqual(7.9f, fraction.Value, 0.001f);
        }

        private void AddFromString(IVariable source, IVariable target)
        {
            var command = new FromString();
            ((VariableReference)Get(command, "_sourceString")).Variable = source;
            ((VariableReference)Get(command, "_outValue")).Variable = target;
            Add(command);
        }

        [UnityTest]
        public IEnumerator ToString_FormatsTheTargetIntoAString()
        {
            var number = _flowchart.AddNewVariableOfContentType<float>("number", 3.14159f);
            var text = (IVariable<string>)_flowchart.AddNewVariableOfContentType<string>("text", "");
            var command = new ToString();
            ((VariableReference)Get(command, "_targetVariable")).Variable = number;
            ((VariableReference)Get(command, "_outValue")).Variable = text;
            ((StringData)Get(command, "_format")).Value = "0.00";
            Add(command);

            yield return Run();

            Assert.AreEqual("3.14", text.Value);
        }

        [UnityTest]
        public IEnumerator ToString_WithoutVariables_WarnsOnceAndContinues()
        {
            Add(new ToString());
            Add(new RecordingHyphommand { label = "after" });
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("ToString"));

            yield return Run();

            Assert.AreEqual("after", string.Join(",", RecordingCommand.Log));
        }

        [UnityTest]
        public IEnumerator StringToFloat_StoresTheNumber_AndTreatsALonePeriodAsZero()
        {
            var result = (IVariable<float>)_flowchart.AddNewVariableOfContentType<float>("result", 5f);
            var command = new StringToFloat();
            ((StringData)Get(command, "_input")).Value = "2.5";
            ((VariableReference)Get(command, "_output")).Variable = result;
            Add(command);
            yield return Run();
            Assert.AreEqual(2.5f, result.Value, 0.001f);

            ((StringData)Get(command, "_input")).Value = ".";
            yield return Run();
            Assert.AreEqual(0f, result.Value);
        }

        [UnityTest]
        public IEnumerator StringToFloat_WithBadText_LogsAnErrorAndKeepsTheValue()
        {
            var result = (IVariable<float>)_flowchart.AddNewVariableOfContentType<float>("result", 5f);
            var command = new StringToFloat();
            ((StringData)Get(command, "_input")).Value = "abc";
            ((VariableReference)Get(command, "_output")).Variable = result;
            Add(command);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("abc"));

            yield return Run();

            Assert.AreEqual(5f, result.Value);
        }

        [UnityTest]
        public IEnumerator TextToFloat_ReadsTheNumberFromAText()
        {
            var textHolder = new GameObject("TextHolder");
            textHolder.AddComponent<UnityEngine.UI.Text>().text = "4.25";
            var result = (IVariable<float>)_flowchart.AddNewVariableOfContentType<float>("result", 0f);
            var command = new TextToFloat();
            ((GameObjectData)Get(command, "_hasTextField")).Value = textHolder;
            ((VariableReference)Get(command, "_output")).Variable = result;
            Add(command);

            yield return Run();

            UnityObj.DestroyImmediate(textHolder);
            Assert.AreEqual(4.25f, result.Value, 0.001f);
        }

        [UnityTest]
        public IEnumerator ReadTextFile_StoresTheFileContents()
        {
            var text = (IVariable<string>)_flowchart.AddNewVariableOfContentType<string>("text", "");
            var command = new ReadTextFile();
            Set(command, "_textFile", new TextAsset("hello file"));
            ((VariableReference)Get(command, "_stringVariable")).Variable = text;
            Add(command);

            yield return Run();

            Assert.AreEqual("hello file", text.Value);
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
