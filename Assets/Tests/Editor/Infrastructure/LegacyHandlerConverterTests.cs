using System.Collections.Generic;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.Infrastructure
{
    /// <summary>
    /// Covers turning legacy (MonoBehaviour) event handlers into Hyphandlers: which settings
    /// carry over, and what happens to the legacy component.
    /// </summary>
    public class LegacyHandlerConverterTests
    {
        private GameObject _fcHolder;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("LegacyHandlerConverterTests_Flowchart");
            _flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
        }

        private T GiveLegacy<T>() where T : AtMycelia.Hyphlow.EventHandler
        {
            var legacy = _fcHolder.AddComponent<T>();
            _block.EventHandler = legacy;
            return legacy;
        }

        private static void SetField(UnityObj target, string field, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private int Migrate(bool recordUndo = false, List<LegacyVariableConverter.Migration> log = null)
        {
            return LegacyHandlerConverter.MigrateFlowchart(_flowchart, recordUndo, log);
        }

        [Test]
        public void ConvertsToTheSuccessor_AndDestroysTheLegacyComponent()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.FlowchartEnabled>();

            int converted = Migrate();

            Assert.AreEqual(1, converted);
            Assert.IsInstanceOf<FlowchartEnabled>(_block.EventHandler);
            Assert.IsTrue(legacy == null, "The legacy component should be gone");
            Assert.AreSame(_block, _block.EventHandler.ParentBlock);
        }

        [Test]
        public void CarriesOverTheSettings()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.GameStarted>();
            SetField(legacy, "_waitForFrames", 7);

            Migrate();

            var converted = (GameStarted)_block.EventHandler;
            var serialized = new SerializedObject(_block);
            Assert.AreEqual(7, serialized.FindProperty("_hyphandler._waitForFrames").intValue);
            Assert.IsNotNull(converted);
        }

        [Test]
        public void CarriesOverFlagsAndTheSuppressSetting()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Mouse>();
            int flags = (int)(AtMycelia.Hyphlow.Mouse.MouseMessageFlags.OnMouseDown |
                AtMycelia.Hyphlow.Mouse.MouseMessageFlags.OnMouseExit);
            SetField(legacy, "FireOn", flags);
            var serializedLegacy = new SerializedObject(legacy);
            serializedLegacy.FindProperty("_suppressBlockAutoSelect").boolValue = true;
            serializedLegacy.ApplyModifiedPropertiesWithoutUndo();

            Migrate();

            var serialized = new SerializedObject(_block);
            Assert.AreEqual(flags, serialized.FindProperty("_hyphandler._fireOn").intValue);
            Assert.IsTrue(serialized.FindProperty("_hyphandler._suppressBlockAutoSelect").boolValue);
        }

        [Test]
        public void CarriesOverEnumsThatAreNotFlags()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.KeyPressed>();
            SetField(legacy, "keyCode", (int)KeyCode.Space);
            SetField(legacy, "keyPressType", (int)KeyPressType.KeyUp);

            Migrate();

            var serialized = new SerializedObject(_block);
            Assert.AreEqual((int)KeyCode.Space, serialized.FindProperty("_hyphandler._keyCode").intValue);
            Assert.AreEqual((int)KeyPressType.KeyUp,
                serialized.FindProperty("_hyphandler._keyPressType").intValue);
        }

        [Test]
        public void CarriesOverEverySettingOfAHandlerWithSeveral()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.AnimatorState>();
            SetField(legacy, "FireOn", (int)AtMycelia.Hyphlow.AnimatorState.AnimatorMessageFlags.OnAnimatorIK);
            SetField(legacy, "IKLayer", 3);

            Migrate();

            var converted = (AtMycelia.Hyphlow.AnimatorState)_block.EventHandler;
            Assert.AreEqual(AtMycelia.Hyphlow.AnimatorState.AnimatorMessageFlags.OnAnimatorIK,
                converted.FireOn);
            Assert.AreEqual(3, converted.IkLayer);
        }

        [Test]
        public void CarriesOverTheMessageOfMessageReceived()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.MessageReceived>();
            var serializedLegacy = new SerializedObject(legacy);
            serializedLegacy.FindProperty("_message._value").stringValue = "Ping";
            serializedLegacy.ApplyModifiedPropertiesWithoutUndo();
            Assert.AreEqual("Ping", legacy.GetSummary(), "Setup: the message should be set");

            Migrate();

            Assert.AreEqual("Ping", _block.EventHandler.GetSummary());
        }

        [Test]
        public void Render_DropsTheBuiltinPipelineMessages()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Render>();
            int legacyFlags = (int)(AtMycelia.Hyphlow.Legacy.Render.RenderMessageFlags.OnPreCull |
                AtMycelia.Hyphlow.Legacy.Render.RenderMessageFlags.OnBecameVisible);
            SetField(legacy, "FireOn", legacyFlags);

            Migrate();

            var converted = (AtMycelia.Hyphlow.Render)_block.EventHandler;
            Assert.AreEqual(AtMycelia.Hyphlow.Render.RenderMessageFlags.OnBecameVisible,
                converted.FireOn);
        }

        [Test]
        public void DescribesEachConversion()
        {
            GiveLegacy<AtMycelia.Hyphlow.Legacy.UpdateTick>();
            var log = new List<LegacyVariableConverter.Migration>();

            Migrate(log: log);

            Assert.AreEqual(1, log.Count);
            Assert.AreEqual("TestBlock", log[0].Key);
            Assert.AreEqual("UpdateTick", log[0].FromType);
            Assert.AreEqual("UpdateTick", log[0].ToType);
            Assert.AreEqual(_fcHolder.name, log[0].Source);
        }

        [Test]
        public void LeavesHyphandlersAndBlocksWithoutHandlersAlone()
        {
            _flowchart.CreateBlock(Vector2.zero);
            var existing = new AtMycelia.Hyphlow.GameStarted();
            _block.EventHandler = existing;

            int converted = Migrate();

            Assert.AreEqual(0, converted);
            Assert.AreSame(existing, _block.EventHandler);
        }

        [Test]
        public void LeavesSubclassesOfLegacyHandlersAlone()
        {
            var custom = _fcHolder.AddComponent<CustomLegacyGameStarted>();
            _block.EventHandler = custom;

            int converted = Migrate();

            Assert.AreEqual(0, converted);
            Assert.AreSame(custom, _block.EventHandler);
        }

        [Test]
        public void CountMigratable_MatchesWhatMigrateConverts()
        {
            GiveLegacy<AtMycelia.Hyphlow.Legacy.GameStarted>();
            Block second = _flowchart.CreateBlock(Vector2.zero) as Block;
            second.EventHandler = _fcHolder.AddComponent<AtMycelia.Hyphlow.Legacy.UpdateTick>();

            Assert.AreEqual(2, LegacyHandlerConverter.CountMigratable(_flowchart));
            Assert.AreEqual(2, Migrate());
            Assert.AreEqual(0, LegacyHandlerConverter.CountMigratable(_flowchart));
        }

        [Test]
        public void ConvertingTwice_DoesNothingTheSecondTime()
        {
            GiveLegacy<AtMycelia.Hyphlow.Legacy.GameStarted>();
            Migrate();

            Assert.AreEqual(0, Migrate());
        }

        [Test]
        public void WithUndo_TheLegacyHandlerComesBack()
        {
            GiveLegacy<AtMycelia.Hyphlow.Legacy.GameStarted>();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();

            Migrate(recordUndo: true);
            Assert.IsInstanceOf<GameStarted>(_block.EventHandler);

            Undo.RevertAllDownToGroup(group);

            Assert.IsInstanceOf<AtMycelia.Hyphlow.Legacy.GameStarted>(_block.EventHandler);
        }
    }
}
