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
    /// Covers the plain C# Math and Vector3 Commands running in a Block.
    /// </summary>
    public class MathHyphommandTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private Block _block;
        private int _variableCount;

        [SetUp]
        public void SetUp()
        {
            RecordingCommand.Log.Clear();
            _go = new GameObject("MathHyphommandTests_Flowchart");
            _flowchart = _go.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
            _variableCount = 0;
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
            for (int frame = 0; frame < 120 && !done; frame++)
            {
                yield return null;
            }

            Assert.IsTrue(done, "The Block never finished.");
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

        private IVariable NewVariable<T>(T startValue = default)
        {
            _variableCount++;
            Muscariable variable = _flowchart.AddNewVariableOfContentType<T>($"var{_variableCount}", startValue);
            variable.Key = $"var{_variableCount}";
            return variable;
        }

        private static void Literal(object command, string field, float value)
        {
            ((FloatData)Get(command, field)).Value = value;
        }

        // Gives the command a float variable to put its result in
        private IVariable FloatOut(object command, string field = "_outValue")
        {
            IVariable variable = NewVariable<float>();
            ((FloatData)Get(command, field)).VarRef = variable;
            return variable;
        }

        private static float ValueOf(IVariable variable)
        {
            return (float)variable.BoxedValue;
        }

        private static void Unary(object command, float input)
        {
            Literal(command, "_inValue", input);
        }

        [UnityTest]
        public IEnumerator UnaryCommands_StoreTheirResult()
        {
            var inverse = new Inv();
            var inverseOfZero = new Inv();
            var log = new Log();
            Set(log, "_mode", Log.Mode.Base10);
            var trig = new Trig();
            Set(trig, "_function", Trig.Function.Deg2Rad);
            var naturalLog = new Log();
            (Hyphommand command, float input, float expected)[] cases =
            {
                (new Abs(), -3f, 3f),
                (new Neg(), 4f, -4f),
                (new Sign(), -2f, -1f),
                (new Sqrt(), 9f, 3f),
                (new Exp(), 0f, 1f),
                (inverse, 4f, 0.25f),
                (inverseOfZero, 0f, 0f),
                (log, 100f, 2f),
                (naturalLog, 1f, 0f),
                (trig, 180f, Mathf.PI),
                (new Curve(), 0.5f, 0.5f)
            };

            var outputs = new IVariable[cases.Length];
            for (int i = 0; i < cases.Length; i++)
            {
                Unary(cases[i].command, cases[i].input);
                outputs[i] = FloatOut(cases[i].command);
                Add(cases[i].command);
            }

            yield return Run();

            for (int i = 0; i < cases.Length; i++)
            {
                Assert.AreEqual(cases[i].expected, ValueOf(outputs[i]), 0.0001f,
                    cases[i].command.GetType().Name);
            }
        }

        [UnityTest]
        public IEnumerator UnaryCommands_ReadTheirInputFromAVariable()
        {
            IVariable input = NewVariable(-7f);
            var abs = new Abs();
            ((FloatData)Get(abs, "_inValue")).VarRef = input;
            IVariable output = FloatOut(abs);
            Add(abs);

            yield return Run();

            Assert.AreEqual(7f, ValueOf(output));
            Assert.IsTrue(abs.HasReference(input));
            Assert.IsTrue(abs.HasReference(output));
            Assert.IsFalse(abs.HasReference(NewVariable(0f)));
        }

        [UnityTest]
        public IEnumerator Clamp_ClampsRepeatsAndPingPongs()
        {
            (Clamp.Mode mode, float value, float expected)[] cases =
            {
                (Clamp.Mode.Clamp, 15f, 10f),
                (Clamp.Mode.Repeat, 12f, 2f),
                (Clamp.Mode.PingPong, 13f, 7f)
            };

            var outputs = new IVariable[cases.Length];
            for (int i = 0; i < cases.Length; i++)
            {
                var clamp = new Clamp();
                Set(clamp, "_mode", cases[i].mode);
                Literal(clamp, "_lower", 0f);
                Literal(clamp, "_upper", 10f);
                Literal(clamp, "_value", cases[i].value);
                outputs[i] = FloatOut(clamp);
                Add(clamp);
            }

            yield return Run();

            for (int i = 0; i < cases.Length; i++)
            {
                Assert.AreEqual(cases[i].expected, ValueOf(outputs[i]), 0.0001f, cases[i].mode.ToString());
            }
        }

        [UnityTest]
        public IEnumerator Lerp_UsesItsMode()
        {
            var lerp = new Lerp();
            Literal(lerp, "_a", 10f);
            Literal(lerp, "_b", 20f);
            Literal(lerp, "_percentage", 1.5f);
            IVariable clamped = FloatOut(lerp);
            var unclamped = new Lerp();
            Set(unclamped, "_mode", Lerp.Mode.LerpUnclamped);
            Literal(unclamped, "_a", 10f);
            Literal(unclamped, "_b", 20f);
            Literal(unclamped, "_percentage", 1.5f);
            IVariable unclampedOut = FloatOut(unclamped);
            Add(lerp);
            Add(unclamped);

            yield return Run();

            Assert.AreEqual(20f, ValueOf(clamped), 0.0001f);
            Assert.AreEqual(25f, ValueOf(unclampedOut), 0.0001f);
        }

        [UnityTest]
        public IEnumerator InvLerp_ClampsOnlyWhenAsked()
        {
            var clamped = new InvLerp();
            var unclamped = new InvLerp();
            Set(unclamped, "_clampResult", false);
            IVariable[] outputs = new IVariable[2];
            InvLerp[] commands = { clamped, unclamped };
            for (int i = 0; i < commands.Length; i++)
            {
                Literal(commands[i], "_a", 0f);
                Literal(commands[i], "_b", 10f);
                Literal(commands[i], "_value", 15f);
                outputs[i] = FloatOut(commands[i]);
                Add(commands[i]);
            }

            yield return Run();

            Assert.AreEqual(1f, ValueOf(outputs[0]), 0.0001f);
            Assert.AreEqual(1.5f, ValueOf(outputs[1]), 0.0001f);
        }

        [UnityTest]
        public IEnumerator Map_MovesAValueBetweenRanges()
        {
            var map = new Map();
            Literal(map, "_initialRangeLower", 0f);
            Literal(map, "_initialRangeUpper", 10f);
            Literal(map, "_value", 5f);
            Literal(map, "_newRangeLower", 100f);
            Literal(map, "_newRangeUpper", 200f);
            IVariable output = FloatOut(map);
            Add(map);

            yield return Run();

            Assert.AreEqual(150f, ValueOf(output), 0.0001f);
        }

        [UnityTest]
        public IEnumerator MinMax_PicksTheSmallerOrTheLarger()
        {
            var min = new MinMax();
            var max = new MinMax();
            Set(max, "_function", MinMax.Function.Max);
            IVariable[] outputs = new IVariable[2];
            MinMax[] commands = { min, max };
            for (int i = 0; i < commands.Length; i++)
            {
                Literal(commands[i], "_inLhsValue", 3f);
                Literal(commands[i], "_inRhsValue", 8f);
                outputs[i] = FloatOut(commands[i]);
                Add(commands[i]);
            }

            yield return Run();

            Assert.AreEqual(3f, ValueOf(outputs[0]));
            Assert.AreEqual(8f, ValueOf(outputs[1]));
        }

        [UnityTest]
        public IEnumerator Pow_RaisesTheBaseToTheExponent()
        {
            var pow = new Pow();
            Literal(pow, "_baseValue", 2f);
            Literal(pow, "_exponentValue", 3f);
            IVariable output = FloatOut(pow);
            Add(pow);

            yield return Run();

            Assert.AreEqual(8f, ValueOf(output), 0.0001f);
            Assert.AreEqual($"{output.Key} = 2^3", pow.GetSummary());
        }

        [UnityTest]
        public IEnumerator ToInt_RoundsFloorsAndCeils()
        {
            IVariable[] outputs = new IVariable[3];
            ToInt.Mode[] modes = { ToInt.Mode.RoundToInt, ToInt.Mode.FloorToInt, ToInt.Mode.CeilToInt };
            for (int i = 0; i < modes.Length; i++)
            {
                var toInt = new ToInt();
                Set(toInt, "_function", modes[i]);
                Literal(toInt, "_inValue", 2.6f);
                outputs[i] = NewVariable(0);
                ((IntegerData)Get(toInt, "_outValue")).VarRef = outputs[i];
                Add(toInt);
            }

            yield return Run();

            Assert.AreEqual(3, (int)outputs[0].BoxedValue);
            Assert.AreEqual(2, (int)outputs[1].BoxedValue);
            Assert.AreEqual(3, (int)outputs[2].BoxedValue);
        }

        [UnityTest]
        public IEnumerator Round_RoundsToDecimalPlaces_AndCanAlsoGiveText()
        {
            var round = new Round();
            Set(round, "_function", Round.Mode.Floor);
            Unary(round, 2.567f);
            ((IntegerData)Get(round, "_decimalPlaces")).Value = 2;
            ((BooleanData)Get(round, "_fixedDecimalPlaces")).Value = true;
            IVariable output = FloatOut(round);
            IVariable text = NewVariable("");
            ((StringData)Get(round, "_stringOutValue")).VarRef = text;
            Add(round);

            yield return Run();

            Assert.AreEqual(2.56f, ValueOf(output), 0.0001f);
            Assert.AreEqual(2.56f.ToString("F2"), (string)text.BoxedValue);
        }

        [UnityTest]
        public IEnumerator Round_WithoutATextVariable_StillRounds()
        {
            var round = new Round();
            Unary(round, 2.5f);
            IVariable output = FloatOut(round);
            Add(round);

            yield return Run();

            Assert.AreEqual(2f, ValueOf(output), 0.0001f, "Round goes to the even number, like Mathf.Round");
        }

        [Test]
        public void SummariesAndReferences_UseTheLinkedVariables()
        {
            var clamp = new Clamp();
            Assert.AreEqual("Error: no output value selected", clamp.GetSummary());

            IVariable output = FloatOut(clamp);
            Set(clamp, "_mode", Clamp.Mode.Repeat);
            Add(clamp);

            Assert.AreEqual($"{output.Key} = Clamp & Repeat", clamp.GetSummary());
            Assert.IsTrue(clamp.HasReference(output));
        }

        private IVariable Vector3Variable(Vector3 value) => NewVariable(value);

        [UnityTest]
        public IEnumerator Vector3Arithmetic_AppliesItsOperation()
        {
            Vector3Arithmetic.Operation[] operations =
            {
                Vector3Arithmetic.Operation.Add,
                Vector3Arithmetic.Operation.Sub,
                Vector3Arithmetic.Operation.Mul,
                Vector3Arithmetic.Operation.Div
            };
            var outputs = new IVariable[operations.Length];
            for (int i = 0; i < operations.Length; i++)
            {
                var arithmetic = new Vector3Arithmetic();
                Set(arithmetic, "_operation", operations[i]);
                ((Vector3Data)Get(arithmetic, "_lhs")).Value = new Vector3(8f, 6f, 4f);
                ((Vector3Data)Get(arithmetic, "_rhs")).Value = new Vector3(2f, 3f, 4f);
                outputs[i] = Vector3Variable(Vector3.zero);
                ((VariableReference)Get(arithmetic, "_outputVar")).Variable = outputs[i];
                Add(arithmetic);
            }

            yield return Run();

            Assert.AreEqual(new Vector3(10f, 9f, 8f), (Vector3)outputs[0].BoxedValue);
            Assert.AreEqual(new Vector3(6f, 3f, 0f), (Vector3)outputs[1].BoxedValue);
            Assert.AreEqual(new Vector3(16f, 18f, 16f), (Vector3)outputs[2].BoxedValue);
            Assert.AreEqual(new Vector3(4f, 2f, 1f), (Vector3)outputs[3].BoxedValue);
        }

        [UnityTest]
        public IEnumerator Vector3Arithmetic_WithoutAnOutput_WarnsAndContinues()
        {
            Add(new Vector3Arithmetic());
            Add(new RecordingHyphommand { label = "after" });
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("no output variable"));

            yield return Run();

            Assert.AreEqual("after", string.Join(",", RecordingCommand.Log));
        }

        [UnityTest]
        public IEnumerator Vector3Fields_GetsAndSetsTheComponents()
        {
            IVariable source = Vector3Variable(new Vector3(1f, 2f, 3f));
            var get = new Vector3Fields();
            ((VariableReference)Get(get, "_vec3Var")).Variable = source;
            IVariable x = FloatOut(get, "_x");
            IVariable y = FloatOut(get, "_y");
            IVariable z = FloatOut(get, "_z");

            IVariable target = Vector3Variable(Vector3.zero);
            var set = new Vector3Fields();
            Set(set, "_getOrSet", BaseVariableProperty.GetSet.Set);
            ((VariableReference)Get(set, "_vec3Var")).Variable = target;
            Literal(set, "_x", 7f);
            Literal(set, "_y", 8f);
            Literal(set, "_z", 9f);
            Add(get);
            Add(set);

            yield return Run();

            Assert.AreEqual(1f, ValueOf(x));
            Assert.AreEqual(2f, ValueOf(y));
            Assert.AreEqual(3f, ValueOf(z));
            Assert.AreEqual(new Vector3(7f, 8f, 9f), (Vector3)target.BoxedValue);
            Assert.AreEqual($"Get ({source.Key})", get.GetSummary());
            Assert.IsTrue(set.HasReference(target));
        }

        [UnityTest]
        public IEnumerator Vector3Normalise_NormalisesIntoTheOutput()
        {
            var normalise = new Vector3Normalise();
            ((Vector3Data)Get(normalise, "_vecThreeIn")).Value = new Vector3(0f, 5f, 0f);
            IVariable output = Vector3Variable(Vector3.zero);
            ((VariableReference)Get(normalise, "_vecThreeOut")).Variable = output;
            Add(normalise);

            yield return Run();

            Assert.AreEqual(Vector3.up, (Vector3)output.BoxedValue);
            Assert.AreEqual(output.Key, normalise.GetSummary());
            Assert.IsTrue(normalise.HasReference(output));
        }

        [Test]
        public void Vector3Normalise_WithoutAnOutput_CanBeAskedForReferences()
        {
            var normalise = new Vector3Normalise();
            Add(normalise);

            Assert.AreEqual("Needs output var", normalise.GetSummary());
            Assert.IsFalse(normalise.HasReference(NewVariable(Vector3.zero)));
        }

        [UnityTest]
        public IEnumerator Vector3ToVector2_DropsTheZ()
        {
            IVariable source = Vector3Variable(new Vector3(4f, 5f, 6f));
            IVariable target = NewVariable(Vector2.zero);
            var convert = new Vector3ToVector2();
            ((VariableReference)Get(convert, "_vecThree")).Variable = source;
            ((VariableReference)Get(convert, "_vecTwo")).Variable = target;
            Add(convert);

            yield return Run();

            Assert.AreEqual(new Vector2(4f, 5f), (Vector2)target.BoxedValue);
            Assert.AreEqual($"Converting {source.Key} to {target.Key}", convert.GetSummary());
        }

        [UnityTest]
        public IEnumerator Vector3ToVector2_WithoutVariables_WarnsAndContinues()
        {
            Add(new Vector3ToVector2());
            Add(new RecordingHyphommand { label = "after" });
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("have to be selected"));

            yield return Run();

            Assert.AreEqual("after", string.Join(",", RecordingCommand.Log));
        }
    }
}
