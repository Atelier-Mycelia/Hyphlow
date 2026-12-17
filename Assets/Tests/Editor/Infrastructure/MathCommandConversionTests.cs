using System.Collections.Generic;
using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;
using Legacy = AtMycelia.Hyphlow.Legacy;

namespace VScriptingTests.Infrastructure
{
    /// <summary>
    /// Covers turning the legacy Math and Vector3 Commands into Hyphommands.
    /// </summary>
    public class MathCommandConversionTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private GameObject _go;
        private Flowchart _flowchart;
        private Block _block;
        private int _variableCount;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("MathCommandConversionTests");
            _flowchart = _go.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
        }

        private T AddLegacy<T>() where T : Command
        {
            var legacy = _go.AddComponent<T>();
            _block.Add(legacy, triggerSignals: false);
            _block.UpdateIndentLevels();
            return legacy;
        }

        private T Migrate<T>(int index = 0) where T : Hyphommand
        {
            LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);
            Assert.IsInstanceOf<T>(_block.CommandList[index]);
            return (T)_block.CommandList[index];
        }

        private Muscariable AddVariable<T>(T value)
        {
            string key = $"variable{_variableCount++}";
            Muscariable variable = _flowchart.AddNewVariableOfContentType<T>(key, value);
            variable.Key = key;
            return variable;
        }

        private static T Field<T>(object command, string name)
        {
            return (T)command.GetType().GetField(name, Private).GetValue(command);
        }

        private static void SetField(object command, string name, object value)
        {
            command.GetType().GetField(name, Private).SetValue(command, value);
        }

        [Test]
        public void EveryMathAndVector3Command_ConvertsAndLeavesNoLegacyComponent()
        {
            var legacyTypes = new List<System.Type>
            {
                typeof(Legacy.Abs), typeof(Legacy.Clamp), typeof(Legacy.Curve), typeof(Legacy.Exp),
                typeof(Legacy.Inv), typeof(Legacy.InvLerp), typeof(Legacy.Lerp), typeof(Legacy.Log),
                typeof(Legacy.Map), typeof(Legacy.MinMax), typeof(Legacy.Neg), typeof(Legacy.Pow),
                typeof(Legacy.Round), typeof(Legacy.Sign), typeof(Legacy.Sqrt), typeof(Legacy.ToInt),
                typeof(Legacy.Trig), typeof(Legacy.Vector3Arithmetic), typeof(Legacy.Vector3Fields),
                typeof(Legacy.Vector3Normalise), typeof(Legacy.Vector3ToVector2)
            };
            var legacies = new List<Command>();
            foreach (System.Type type in legacyTypes)
            {
                var legacy = (Command)_go.AddComponent(type);
                _block.Add(legacy, triggerSignals: false);
                legacies.Add(legacy);
            }

            int converted = LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);

            Assert.AreEqual(legacyTypes.Count, converted);
            Assert.AreEqual(legacyTypes.Count, _block.CommandList.Count);
            foreach (ICommand command in _block.CommandList)
            {
                Assert.IsInstanceOf<Hyphommand>(command);
            }
            foreach (Command legacy in legacies)
            {
                Assert.IsTrue(legacy == null, "A legacy component was left behind");
            }
        }

        [Test]
        public void UnaryCommands_KeepTheirInputAndOutput()
        {
            Muscariable input = AddVariable(2f);
            Muscariable output = AddVariable(0f);
            var legacy = AddLegacy<Legacy.Sqrt>();
            Field<FloatData>(legacy, "_inValue").VarRef = input;
            Field<FloatData>(legacy, "_outValue").VarRef = output;

            var converted = Migrate<Sqrt>();

            Assert.AreSame(input, Field<FloatData>(converted, "_inValue").VarRef);
            Assert.AreSame(output, Field<FloatData>(converted, "_outValue").VarRef);
            Assert.IsTrue(converted.HasReference(input));
        }

        [Test]
        public void UnaryCommands_KeepTheirExtraSettings()
        {
            var log = AddLegacy<Legacy.Log>();
            SetField(log, "mode", Legacy.Log.Mode.Base10);
            var trig = AddLegacy<Legacy.Trig>();
            SetField(trig, "function", Legacy.Trig.Function.Tan);
            var curve = AddLegacy<Legacy.Curve>();
            SetField(curve, "curve", AnimationCurve.Constant(0f, 1f, 5f));

            LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);

            Assert.AreEqual(Log.Mode.Base10, Field<Log.Mode>(_block.CommandList[0], "_mode"));
            Assert.AreEqual(Trig.Function.Tan, Field<Trig.Function>(_block.CommandList[1], "_function"));
            Assert.AreEqual(5f, Field<AnimationCurve>(_block.CommandList[2], "_curve").Evaluate(0.5f));
        }

        [Test]
        public void Round_KeepsItsSettings()
        {
            Muscariable text = AddVariable("");
            var legacy = AddLegacy<Legacy.Round>();
            SetField(legacy, "_function", Legacy.Round.Mode.Ceil);
            Field<IntegerData>(legacy, "_decimalPlaces").Value = 3;
            Field<BooleanData>(legacy, "_fixedDecimalPlaces").Value = true;
            Field<StringData>(legacy, "_stringOutValue").VarRef = text;

            var converted = Migrate<Round>();

            Assert.AreEqual(Round.Mode.Ceil, Field<Round.Mode>(converted, "_function"));
            Assert.AreEqual(3, Field<IntegerData>(converted, "_decimalPlaces").Value);
            Assert.IsTrue(Field<BooleanData>(converted, "_fixedDecimalPlaces").Value);
            Assert.AreSame(text, Field<StringData>(converted, "_stringOutValue").VarRef);
            Assert.IsTrue(converted.HasReference(text));
        }

        [Test]
        public void Clamp_KeepsItsModeBoundsAndLinks()
        {
            Muscariable output = AddVariable(0f);
            var legacy = AddLegacy<Legacy.Clamp>();
            SetField(legacy, "mode", Legacy.Clamp.Mode.PingPong);
            Field<FloatData>(legacy, "lower").Value = 2f;
            Field<FloatData>(legacy, "upper").Value = 8f;
            Field<FloatData>(legacy, "value").Value = 11f;
            Field<FloatData>(legacy, "outValue").VarRef = output;

            var converted = Migrate<Clamp>();

            Assert.AreEqual(Clamp.Mode.PingPong, Field<Clamp.Mode>(converted, "_mode"));
            Assert.AreEqual(2f, Field<FloatData>(converted, "_lower").Value);
            Assert.AreEqual(8f, Field<FloatData>(converted, "_upper").Value);
            Assert.AreEqual(11f, Field<FloatData>(converted, "_value").Value);
            Assert.AreSame(output, Field<FloatData>(converted, "_outValue").VarRef);
        }

        [Test]
        public void TheOtherMathCommands_KeepTheirValues()
        {
            var lerp = AddLegacy<Legacy.Lerp>();
            SetField(lerp, "mode", Legacy.Lerp.Mode.LerpAngle);
            Field<FloatData>(lerp, "a").Value = 5f;
            Field<FloatData>(lerp, "percentage").Value = 0.25f;

            var invLerp = AddLegacy<Legacy.InvLerp>();
            SetField(invLerp, "clampResult", false);
            Field<FloatData>(invLerp, "b").Value = 30f;

            var map = AddLegacy<Legacy.Map>();
            Field<FloatData>(map, "newRangeUpper").Value = 99f;

            var minMax = AddLegacy<Legacy.MinMax>();
            SetField(minMax, "function", Legacy.MinMax.Function.Max);
            Field<FloatData>(minMax, "inLHSValue").Value = 4f;
            Field<FloatData>(minMax, "inRHSValue").Value = 6f;

            var pow = AddLegacy<Legacy.Pow>();
            Field<FloatData>(pow, "baseValue").Value = 3f;
            Field<FloatData>(pow, "exponentValue").Value = 4f;

            var toInt = AddLegacy<Legacy.ToInt>();
            SetField(toInt, "function", Legacy.ToInt.Mode.CeilToInt);
            Field<FloatData>(toInt, "inValue").Value = 1.2f;

            LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);

            ICommand lerpResult = _block.CommandList[0];
            Assert.AreEqual(Lerp.Mode.LerpAngle, Field<Lerp.Mode>(lerpResult, "_mode"));
            Assert.AreEqual(5f, Field<FloatData>(lerpResult, "_a").Value);
            Assert.AreEqual(1f, Field<FloatData>(lerpResult, "_b").Value, "The default of B");
            Assert.AreEqual(0.25f, Field<FloatData>(lerpResult, "_percentage").Value);

            ICommand invLerpResult = _block.CommandList[1];
            Assert.IsFalse(Field<bool>(invLerpResult, "_clampResult"));
            Assert.AreEqual(30f, Field<FloatData>(invLerpResult, "_b").Value);

            ICommand mapResult = _block.CommandList[2];
            Assert.AreEqual(99f, Field<FloatData>(mapResult, "_newRangeUpper").Value);

            ICommand minMaxResult = _block.CommandList[3];
            Assert.AreEqual(MinMax.Function.Max, Field<MinMax.Function>(minMaxResult, "_function"));
            Assert.AreEqual(4f, Field<FloatData>(minMaxResult, "_inLhsValue").Value);
            Assert.AreEqual(6f, Field<FloatData>(minMaxResult, "_inRhsValue").Value);

            ICommand powResult = _block.CommandList[4];
            Assert.AreEqual(3f, Field<FloatData>(powResult, "_baseValue").Value);
            Assert.AreEqual(4f, Field<FloatData>(powResult, "_exponentValue").Value);

            ICommand toIntResult = _block.CommandList[5];
            Assert.AreEqual(ToInt.Mode.CeilToInt, Field<ToInt.Mode>(toIntResult, "_function"));
            Assert.AreEqual(1.2f, Field<FloatData>(toIntResult, "_inValue").Value);
        }

        [Test]
        public void Vector3Arithmetic_KeepsItsOperationValuesAndOutput()
        {
            Muscariable output = AddVariable(Vector3.zero);
            var legacy = AddLegacy<Legacy.Vector3Arithmetic>();
            SetField(legacy, "_operation", Legacy.Vector3Arithmetic.Operation.Div);
            Field<Vector3Data>(legacy, "_lhs").Value = new Vector3(1f, 2f, 3f);
            Field<Vector3Data>(legacy, "_rhs").Value = new Vector3(4f, 5f, 6f);
            SetField(legacy, "_outputVar", new VariableReference { Variable = output });

            var converted = Migrate<Vector3Arithmetic>();

            Assert.AreEqual(Vector3Arithmetic.Operation.Div,
                Field<Vector3Arithmetic.Operation>(converted, "_operation"));
            Assert.AreEqual(new Vector3(1f, 2f, 3f), Field<Vector3Data>(converted, "_lhs").Value);
            Assert.AreEqual(new Vector3(4f, 5f, 6f), Field<Vector3Data>(converted, "_rhs").Value);
            Assert.AreSame(output, Field<VariableReference>(converted, "_outputVar").Variable);
        }

        [Test]
        public void Vector3Fields_KeepsItsDirectionAndVariables()
        {
            Muscariable vector = AddVariable(Vector3.zero);
            Muscariable x = AddVariable(0f);
            var legacy = AddLegacy<Legacy.Vector3Fields>();
            SetField(legacy, "_getOrSet", Legacy.Vector3Fields.GetSet.Set);
            SetField(legacy, "_vec3Var", new VariableReference { Variable = vector });
            Field<FloatData>(legacy, "_x").VarRef = x;
            Field<FloatData>(legacy, "_z").Value = 9f;

            var converted = Migrate<Vector3Fields>();

            Assert.AreEqual((int)Legacy.Vector3Fields.GetSet.Set,
                (int)Field<BaseVariableProperty.GetSet>(converted, "_getOrSet"));
            Assert.AreSame(vector, Field<VariableReference>(converted, "_vec3Var").Variable);
            Assert.AreSame(x, Field<FloatData>(converted, "_x").VarRef);
            Assert.AreEqual(9f, Field<FloatData>(converted, "_z").Value);
        }

        [Test]
        public void Vector3NormaliseAndToVector2_KeepTheirVariables()
        {
            Muscariable inVector = AddVariable(Vector3.one);
            Muscariable outVector = AddVariable(Vector3.zero);
            Muscariable flat = AddVariable(Vector2.zero);

            var normalise = AddLegacy<Legacy.Vector3Normalise>();
            Field<Vector3Data>(normalise, "vecThreeIn").VarRef = inVector;
            SetField(normalise, "_vecThreeOut", new VariableReference { Variable = outVector });
            var toVector2 = AddLegacy<Legacy.Vector3ToVector2>();
            SetField(toVector2, "_vecThree", new VariableReference { Variable = outVector });
            SetField(toVector2, "_vecTwo", new VariableReference { Variable = flat });

            LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);

            ICommand normaliseResult = _block.CommandList[0];
            Assert.AreSame(inVector, Field<Vector3Data>(normaliseResult, "_vecThreeIn").VarRef);
            Assert.AreSame(outVector, Field<VariableReference>(normaliseResult, "_vecThreeOut").Variable);
            ICommand toVector2Result = _block.CommandList[1];
            Assert.AreSame(outVector, Field<VariableReference>(toVector2Result, "_vecThree").Variable);
            Assert.AreSame(flat, Field<VariableReference>(toVector2Result, "_vecTwo").Variable);
        }
    }
}
