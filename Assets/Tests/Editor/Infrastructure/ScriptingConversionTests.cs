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
    /// Covers turning the simple legacy Scripting Commands into Hyphommands.
    /// </summary>
    public class ScriptingConversionTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private GameObject _go;
        private GameObject _target;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("ScriptingConversionTests");
            _target = new GameObject("ScriptingConversionTests_Target");
            _flowchart = _go.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
            UnityObj.DestroyImmediate(_target);
        }

        private T AddLegacy<T>() where T : Command
        {
            var legacy = _go.AddComponent<T>();
            _block.Add(legacy, triggerSignals: false);
            _block.UpdateIndentLevels();
            return legacy;
        }

        private T Migrate<T>() where T : Hyphommand
        {
            LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);
            Assert.IsInstanceOf<T>(_block.CommandList[0]);
            return (T)_block.CommandList[0];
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
        public void EverySimpleScriptingCommand_ConvertsAndLeavesNoLegacyComponent()
        {
            var legacyTypes = new List<System.Type>
            {
                typeof(Legacy.DebugLog), typeof(Legacy.DebugBreak), typeof(Legacy.ThrowException),
                typeof(Legacy.AssertCommand), typeof(Legacy.OpenURL), typeof(Legacy.SetActive),
                typeof(Legacy.Destroy), typeof(Legacy.DestroyOnLoad)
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
        public void DebugLog_KeepsItsTypeAndMessage()
        {
            var legacy = AddLegacy<Legacy.DebugLog>();
            SetField(legacy, "_logType", DebugLogType.Warning);
            Field<StringDataMulti>(legacy, "_logMessage").Value = "Hello {$name}";

            var log = Migrate<AtMycelia.Hyphlow.DebugLog>();

            Assert.AreEqual(DebugLogType.Warning, Field<DebugLogType>(log, "_logType"));
            Assert.AreEqual("Hello {$name}", Field<StringDataMulti>(log, "_logMessage").Value);
        }

        [Test]
        public void DebugBreak_KeepsItsEnabledState()
        {
            var legacy = AddLegacy<Legacy.DebugBreak>();
            Field<BooleanData>(legacy, "enabled").Value = false;

            var debugBreak = Migrate<AtMycelia.Hyphlow.DebugBreak>();

            Assert.IsFalse(Field<BooleanData>(debugBreak, "_breakEnabled").Value);
            Assert.AreEqual("disabled", debugBreak.GetSummary());
        }

        [Test]
        public void ThrowException_KeepsItsMessage()
        {
            var legacy = AddLegacy<Legacy.ThrowException>();
            SetField(legacy, "message", new StringData("Boom"));

            var thrower = Migrate<AtMycelia.Hyphlow.ThrowException>();

            Assert.AreEqual("Boom", thrower.GetSummary());
        }

        [Test]
        public void AssertCommand_KeepsItsVariablesMethodAndMessage()
        {
            Muscariable first = _flowchart.AddNewVariableOfContentType<int>("first", 1);
            Muscariable second = _flowchart.AddNewVariableOfContentType<int>("second", 2);
            var legacy = AddLegacy<Legacy.AssertCommand>();
            SetField(legacy, "message", new StringData("They should differ"));
            SetField(legacy, "_aRef", new VariableReference { Variable = first });
            SetField(legacy, "_bRef", new VariableReference { Variable = second });
            SetField(legacy, "method", Legacy.AssertCommand.Method.AreNotEqual);

            var assertion = Migrate<AtMycelia.Hyphlow.AssertCommand>();

            Assert.AreSame(first, Field<VariableReference>(assertion, "_a").Variable);
            Assert.AreSame(second, Field<VariableReference>(assertion, "_b").Variable);
            Assert.AreEqual(AtMycelia.Hyphlow.AssertCommand.Method.AreNotEqual,
                Field<AtMycelia.Hyphlow.AssertCommand.Method>(assertion, "_method"));
            Assert.AreEqual("They should differ", Field<StringData>(assertion, "_message").Value);
        }

        [Test]
        public void OpenURL_KeepsItsUrl()
        {
            var legacy = AddLegacy<Legacy.OpenURL>();
            Field<StringData>(legacy, "url").Value = "https://example.com";

            var open = Migrate<AtMycelia.Hyphlow.OpenURL>();

            Assert.AreEqual("https://example.com", open.GetSummary());
        }

        [Test]
        public void SetActive_KeepsItsTargetAndState()
        {
            var legacy = AddLegacy<Legacy.SetActive>();
            Field<GameObjectData>(legacy, "_targetGameObject").Value = _target;
            Field<BooleanData>(legacy, "_activeState").Value = true;

            var setActive = Migrate<AtMycelia.Hyphlow.SetActive>();

            Assert.AreSame(_target, Field<GameObjectData>(setActive, "_targetGameObject").Value);
            Assert.IsTrue(Field<BooleanData>(setActive, "_activeState").Value);
        }

        [Test]
        public void Destroy_KeepsItsTargetAndDelay()
        {
            var legacy = AddLegacy<Legacy.Destroy>();
            SetField(legacy, "_targetGameObject", new GameObjectData(_target));
            Field<FloatData>(legacy, "_destroyInXSeconds").Value = 2.5f;

            var destroy = Migrate<AtMycelia.Hyphlow.Destroy>();

            Assert.AreSame(_target, Field<GameObjectData>(destroy, "_targetGameObject").Value);
            Assert.AreEqual(2.5f, Field<FloatData>(destroy, "_destroyInXSeconds").Value);
        }

        [Test]
        public void DestroyOnLoad_KeepsItsTarget()
        {
            var legacy = AddLegacy<Legacy.DestroyOnLoad>();
            SetField(legacy, "target", new GameObjectData(_target));

            var keep = Migrate<AtMycelia.Hyphlow.DestroyOnLoad>();

            Assert.AreSame(_target, Field<GameObjectData>(keep, "_target").Value);
        }
    }
}
