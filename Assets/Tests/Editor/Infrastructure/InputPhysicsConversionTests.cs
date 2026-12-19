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
    /// Covers turning the legacy Input, Physics, Priority and Scene Commands into Hyphommands.
    /// </summary>
    public class InputPhysicsConversionTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private GameObject _go;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("InputPhysicsConversionTests");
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

        private static T Field<T>(object command, string name)
        {
            return (T)command.GetType().GetField(name, Private).GetValue(command);
        }

        private static void SetField(object command, string name, object value)
        {
            command.GetType().GetField(name, Private).SetValue(command, value);
        }

        private Muscariable AddVariable<T>(string key, T value)
        {
            Muscariable variable = _flowchart.AddNewVariableOfContentType<T>(key, value);
            variable.Key = key;
            return variable;
        }

        [Test]
        public void EveryInputPhysicsPriorityAndSceneCommand_ConvertsAndLeavesNoLegacyComponent()
        {
            var legacyTypes = new List<System.Type>
            {
                typeof(Legacy.GetAxis), typeof(Legacy.GetKey), typeof(Legacy.GetMousePosition),
                typeof(Legacy.ReloadScene), typeof(Legacy.AddForce2D), typeof(Legacy.AddTorque2D),
                typeof(Legacy.StopMotionRigidBody2D), typeof(Legacy.FungusPriorityCount),
                typeof(Legacy.FungusPriorityDecrease), typeof(Legacy.FungusPriorityIncrease),
                typeof(Legacy.FungusPriorityReset)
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
        public void GetAxis_KeepsItsSettings()
        {
            Muscariable output = AddVariable("axisValue", 0f);
            var legacy = AddLegacy<Legacy.GetAxis>();
            Field<StringData>(legacy, "_axisName").Value = "Horizontal";
            Field<BooleanData>(legacy, "_useRaw").Value = true;
            SetField(legacy, "_outValueRef", new VariableReference { Variable = output });

            var converted = Migrate<GetAxis>();

            Assert.AreEqual("Horizontal", Field<StringData>(converted, "_axisName").Value);
            Assert.IsTrue(Field<BooleanData>(converted, "_useRaw").Value);
            Assert.AreSame(output, Field<VariableReference>(converted, "_outValue").Variable);
            Assert.IsTrue(converted.HasReference(output));
        }

        [Test]
        public void GetKey_KeepsItsSettings()
        {
            Muscariable output = AddVariable("keyValue", 0);
            var legacy = AddLegacy<Legacy.GetKey>();
            SetField(legacy, "_keyCode", KeyCode.Space);
            SetField(legacy, "_keyCodeNegative", KeyCode.LeftShift);
            Field<StringData>(legacy, "_keyCodeName").Value = "a";
            Field<StringData>(legacy, "_keyCodeNameNegative").Value = "b";
            SetField(legacy, "_keyQueryType", Legacy.GetKey.InputKeyQueryType.Up);
            SetField(legacy, "_outValue", new VariableReference { Variable = output });

            var converted = Migrate<GetKey>();

            Assert.AreEqual(KeyCode.Space, Field<KeyCode>(converted, "_keyCode"));
            Assert.AreEqual(KeyCode.LeftShift, Field<KeyCode>(converted, "_keyCodeNegative"));
            Assert.AreEqual("a", Field<StringData>(converted, "_keyCodeName").Value);
            Assert.AreEqual("b", Field<StringData>(converted, "_keyCodeNameNegative").Value);
            Assert.AreEqual(GetKey.InputKeyQueryType.Up,
                Field<GetKey.InputKeyQueryType>(converted, "_keyQueryType"));
            Assert.AreSame(output, Field<VariableReference>(converted, "_outValue").Variable);
        }

        [Test]
        public void GetMousePosition_KeepsItsVariables()
        {
            Muscariable screen = AddVariable("screen", Vector2.zero);
            Muscariable world = AddVariable("world", Vector3.zero);
            var legacy = AddLegacy<Legacy.GetMousePosition>();
            SetField(legacy, "_screenPositionRef", new VariableReference { Variable = screen });
            SetField(legacy, "_worldPositionRef", new VariableReference { Variable = world });

            var converted = Migrate<GetMousePosition>();

            Assert.AreSame(screen, Field<VariableReference>(converted, "_screenPosition").Variable);
            Assert.AreSame(world, Field<VariableReference>(converted, "_worldPosition").Variable);
            Assert.IsNull(Field<VariableReference>(converted, "_viewPosition").Variable);
            Assert.IsTrue(converted.HasReference(screen));
        }

        [Test]
        public void ReloadScene_KeepsItsLoadingImage()
        {
            var image = new Texture2D(2, 2);
            try
            {
                var legacy = AddLegacy<Legacy.ReloadScene>();
                Field<TextureData>(legacy, "_loadingImage").Value = image;

                var converted = Migrate<ReloadScene>();

                Assert.AreSame(image, Field<Texture2D>(converted, "_loadingImage"));
            }
            finally
            {
                UnityObj.DestroyImmediate(image);
            }
        }

        [Test]
        public void AddForce2D_KeepsItsSettings()
        {
            var legacy = AddLegacy<Legacy.AddForce2D>();
            SetField(legacy, "_forceMode", ForceMode2D.Impulse);
            SetField(legacy, "_forceFunction", Legacy.AddForce2D.ForceFunction.AddRelativeForce);
            Field<Vector2Data>(legacy, "_force").Value = new Vector2(1f, 2f);
            Field<FloatData>(legacy, "_forceScaleFactor").Value = 4f;
            Field<Vector2Data>(legacy, "_atPosition").Value = new Vector2(7f, 8f);

            var converted = Migrate<AddForce2D>();

            Assert.AreEqual(ForceMode2D.Impulse, Field<ForceMode2D>(converted, "_forceMode"));
            Assert.AreEqual(AddForce2D.ForceFunction.AddRelativeForce,
                Field<AddForce2D.ForceFunction>(converted, "_forceFunction"));
            Assert.AreEqual(new Vector2(1f, 2f), Field<Vector2Data>(converted, "_force").Value);
            Assert.AreEqual(4f, Field<FloatData>(converted, "_forceScaleFactor").Value);
            Assert.AreEqual(new Vector2(7f, 8f), Field<Vector2Data>(converted, "_atPosition").Value);
        }

        [Test]
        public void AddTorque2DAndStopMotion_KeepTheirSettings()
        {
            var torque = AddLegacy<Legacy.AddTorque2D>();
            SetField(torque, "_forceMode", ForceMode2D.Impulse);
            Field<FloatData>(torque, "_force").Value = 9f;
            var stop = AddLegacy<Legacy.StopMotionRigidBody2D>();
            SetField(stop, "_motionToStop", Legacy.StopMotionRigidBody2D.Motion.AngularVelocity);

            LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);

            Assert.AreEqual(ForceMode2D.Impulse, Field<ForceMode2D>(_block.CommandList[0], "_forceMode"));
            Assert.AreEqual(9f, Field<FloatData>(_block.CommandList[0], "_force").Value);
            Assert.AreEqual(StopMotionRigidBody2D.Motion.AngularVelocity,
                Field<StopMotionRigidBody2D.Motion>(_block.CommandList[1], "_motionToStop"));
        }

        [Test]
        public void FungusPriorityCount_KeepsItsVariable()
        {
            Muscariable output = AddVariable("depth", 0);
            var legacy = AddLegacy<Legacy.FungusPriorityCount>();
            SetField(legacy, "_outVarRef", new VariableReference { Variable = output });

            var converted = Migrate<FungusPriorityCount>();

            Assert.AreSame(output, Field<VariableReference>(converted, "_outVar").Variable);
            Assert.IsTrue(converted.HasReference(output));
        }
    }
}
