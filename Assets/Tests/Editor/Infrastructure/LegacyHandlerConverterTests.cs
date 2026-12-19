using System.Collections.Generic;
using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.MyceliariumInt;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using System.Text.RegularExpressions;
using UnityEngine.TestTools;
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

        private int Migrate(bool recordUndo = false, List<HyphrationMigration> log = null)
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

        private static T FieldOf<T>(object target, string name)
        {
            return (T)target.GetType()
                .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .GetValue(target);
        }

        [Test]
        public void Collision_CarriesOverFlagsTagsAndOutput()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Collision>();
            SetField(legacy, "FireOn", (int)(PhysicsHyphandler.PhysicsMessageType.Enter |
                PhysicsHyphandler.PhysicsMessageType.Exit));
            FieldOf<VarDataTagFilter>(legacy, "_tagFilter").Filters.Add(new StringData("Player"));
            var output = _flowchart.AddNewVariableOfContentType<GameObject>("hit", null);
            FieldOf<VariableReference>(legacy, "_collisionVar").Variable = output;

            Migrate();

            var converted = (AtMycelia.Hyphlow.Collision)_block.EventHandler;
            Assert.AreEqual(PhysicsHyphandler.PhysicsMessageType.Enter |
                PhysicsHyphandler.PhysicsMessageType.Exit, converted.FireOn);
            Assert.AreEqual(1, converted.TagFilter.Filters.Count);
            Assert.AreEqual("Player", converted.TagFilter.Filters[0].Value);
            Assert.AreSame(output, converted.Output.Variable);
        }

        [Test]
        public void Trigger_CarriesOverFlagsTagsAndOutput()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Trigger>();
            SetField(legacy, "FireOn", (int)PhysicsHyphandler.PhysicsMessageType.Stay);
            FieldOf<VarDataTagFilter>(legacy, "_tagFilter").Filters.Add(new StringData("Enemy"));
            var output = _flowchart.AddNewVariableOfContentType<Collider>("hit", null);
            FieldOf<VariableReference>(legacy, "_colliderVar").Variable = output;

            Migrate();

            var converted = (AtMycelia.Hyphlow.Trigger)_block.EventHandler;
            Assert.AreEqual(PhysicsHyphandler.PhysicsMessageType.Stay, converted.FireOn);
            Assert.AreEqual("Enemy", converted.TagFilter.Filters[0].Value);
            Assert.AreSame(output, converted.Output.Variable);
        }

        [Test]
        public void Trigger_CarriesOverAWatchedObject()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Trigger>();
            var target = new GameObject("LegacyHandlerConverterTests_Target");
            try
            {
                FieldOf<GameObjectData>(legacy, "_toWatch").BoxedValue = target;

                Migrate();

                var converted = (AtMycelia.Hyphlow.Trigger)_block.EventHandler;
                Assert.AreSame(target, converted.ToWatch.BoxedValue);
            }
            finally
            {
                UnityObj.DestroyImmediate(target);
            }
        }

        [Test]
        public void Trigger_CarriesOverAWatchedObjectVariable()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Trigger>();
            var target = new GameObject("LegacyHandlerConverterTests_Target");
            try
            {
                var watched = _flowchart.AddNewVariableOfContentType<GameObject>("watched", target);
                FieldOf<GameObjectData>(legacy, "_toWatch").VarRef = watched;

                Migrate();

                var converted = (AtMycelia.Hyphlow.Trigger)_block.EventHandler;
                Assert.AreSame(watched, converted.ToWatch.VarRef);
                Assert.AreSame(target, converted.ToWatch.BoxedValue);
            }
            finally
            {
                UnityObj.DestroyImmediate(target);
            }
        }

        [Test]
        public void Trigger_WithoutAWatchedObject_StillWatchesNothingInParticular()
        {
            GiveLegacy<AtMycelia.Hyphlow.Legacy.Trigger>();

            Migrate();

            var converted = (AtMycelia.Hyphlow.Trigger)_block.EventHandler;
            Assert.IsTrue(converted.ToWatch.BoxedValue == null);
            Assert.IsNull(converted.ToWatch.VarRef);
        }

        [Test]
        public void DescribesEachConversion()
        {
            GiveLegacy<AtMycelia.Hyphlow.Legacy.UpdateTick>();
            var log = new List<HyphrationMigration>();

            Migrate(log: log);

            Assert.AreEqual(1, log.Count);
            Assert.AreEqual("TestBlock", log[0].Key);
            Assert.AreEqual("UpdateTick (legacy)", log[0].FromType);
            Assert.AreEqual("UpdateTick (Hyphandler)", log[0].ToType);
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

            Assert.IsTrue(custom != null, "Setup: the stand-in should have been added");
            Assert.AreEqual(0, converted);
            Assert.AreSame(custom, _block.EventHandler);
        }

        [Test]
        public void ReportsAHandlerWithoutATorchAsSkipped()
        {
            _block.EventHandler = _fcHolder.AddComponent<CustomLegacyGameStarted>();
            var log = new List<HyphrationMigration>();
            LogAssert.Expect(LogType.Warning, new Regex("no Hyphandler successor"));

            Migrate(log: log);

            Assert.AreEqual(1, log.Count);
            Assert.IsTrue(log[0].WasSkipped);
            Assert.AreEqual("CustomLegacyGameStarted (legacy)", log[0].FromType);
        }

        [Test]
        public void Trigger_WatchingItsOwnObject_LeavesTheTargetEmpty()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Trigger>();
            FieldOf<GameObjectData>(legacy, "_toWatch").BoxedValue = _fcHolder;

            Migrate();

            var converted = (AtMycelia.Hyphlow.Trigger)_block.EventHandler;
            Assert.IsTrue(converted.ToWatch.BoxedValue == null);
        }

        [Test]
        public void EveryBuiltInLegacyHandler_PassesTheTorch()
        {
            foreach (var type in TypeCache.GetTypesDerivedFrom<AtMycelia.Hyphlow.EventHandler>())
            {
                if (type.IsAbstract || type.Namespace != "AtMycelia.Hyphlow.Legacy")
                {
                    continue;
                }

                Assert.IsTrue(type.IsDefined(typeof(PassesTorchToAttribute), false), type.Name);
            }
        }

        [Test]
        public void Trigger_KeepsItsOldOutputField_UntilTheVariableHasAnId()
        {
            AssertOldOutputFieldIsKept<AtMycelia.Hyphlow.Legacy.Trigger, ColliderVariable>(
                "colliderVar", "_colliderVar");
        }

        [Test]
        public void Collision_KeepsItsOldOutputField_UntilTheVariableHasAnId()
        {
            AssertOldOutputFieldIsKept<AtMycelia.Hyphlow.Legacy.Collision, CollisionVariable>(
                "collisionVar", "_collisionVar");
        }

        // Fungus never saved variable IDs, and a link made without one is lost
        private void AssertOldOutputFieldIsKept<THandler, TVariable>(string oldField, string newField)
            where THandler : AtMycelia.Hyphlow.EventHandler
            where TVariable : Variable
        {
            var legacy = GiveLegacy<THandler>();
            var output = _fcHolder.AddComponent<TVariable>();
            Assert.AreEqual(Variable.InvalidID, output.ItemId, "Setup: it shouldn't have an ID");
            var serialized = new SerializedObject(legacy);
            serialized.FindProperty(oldField).objectReferenceValue = output;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            RunLoadTimeUpgrade(legacy);

            Assert.IsTrue(FieldOf<TVariable>(legacy, oldField) == output,
                "The old field should be kept while the variable has no ID");

            output.ItemId = 5;
            RunLoadTimeUpgrade(legacy);

            var reference = FieldOf<VariableReference>(legacy, newField);
            Assert.AreEqual(5, reference.ItemId);
            Assert.AreSame(_flowchart, reference.VarOwner);
            Assert.IsTrue(FieldOf<TVariable>(legacy, oldField) == null, "It should have moved");
        }

        // What runs in a delayed call after a legacy handler is loaded
        private static void RunLoadTimeUpgrade(AtMycelia.Hyphlow.EventHandler legacy)
        {
            legacy.GetType()
                .GetMethod("OnAfterDeserializeBackwardsCompat",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(legacy, null);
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

        #region Handlers that refer to variables and controls
        private static void SetObject(UnityObj target, string path, UnityObj value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(path).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static UnityObj ObjectAt(UnityObj target, string path)
        {
            return new SerializedObject(target).FindProperty(path).objectReferenceValue;
        }

        // Legacy components only get an id once their Flowchart has integrated them, which
        // doesn't happen for ones just added to a GameObject, so give them one directly
        private T GiveLegacyVariable<T>(string key, byte id) where T : Variable
        {
            var variable = _fcHolder.AddComponent<T>();
            variable.Key = key;
            variable.ItemId = id;
            return variable;
        }

        // What Hyphration does: handlers first, so they can still see the legacy components
        private void MigrateEverything()
        {
            HyphrationMigrators.Migrate(_flowchart, new HyphrationLogEntry());
        }

        [Test]
        public void LegacyVariableAlreadyStandingInAsAMuscariable_IsRemovedNotAddedAgain()
        {
            // What an earlier automatic migration leaves: the component and its Muscariable
            Muscariable existing = _flowchart.AddNewVariableOfContentType<float>("speed", 1.5f);
            existing.Key = "speed";
            var legacy = GiveLegacyVariable<FloatVariable>("Speed", 9);
            legacy.Value = 1.5f;
            legacy.Scope = existing.Scope;
            var entry = new HyphrationLogEntry();

            HyphrationMigrators.Migrate(_flowchart, entry);
            List<HyphrationMigration> log = entry.Migrations;

            Assert.IsTrue(legacy == null, "The legacy component should be gone");
            Assert.AreEqual(1, _flowchart.Variables.Count);
            var number = (NumberMuscariable)_flowchart.Variables[0];
            Assert.AreEqual("speed", number.Key);
            Assert.AreEqual(existing.ItemId, number.ItemId);
            Assert.AreEqual(1.5d, number.Value);
            Assert.IsTrue(log.Exists(entry => entry.Kind == HyphrationMigration.DuplicateKind));
        }

        [Test]
        public void LegacyVariableWithADifferentValue_IsStillAdded()
        {
            Muscariable existing = _flowchart.AddNewVariableOfContentType<float>("speed", 1.5f);
            existing.Key = "speed";
            var legacy = GiveLegacyVariable<FloatVariable>("speed", 9);
            legacy.Value = 2f;
            legacy.Scope = existing.Scope;

            MigrateEverything();

            Assert.AreEqual(2, _flowchart.Variables.Count);
        }

        [Test]
        public void ReferencesToARemovedDuplicate_FollowToTheMuscariableThatStoodInForIt()
        {
            Muscariable existing = _flowchart.AddNewVariableOfContentType(typeof(GameObject), "hit");
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Particle>();
            var holder = GiveLegacyVariable<GameObjectVariable>("hit", 9);
            SetObject(legacy, "GOcolliderVar", holder);
            holder.Scope = existing.Scope;
            Assert.AreNotEqual(existing.ItemId, holder.ItemId);

            MigrateEverything();

            Assert.AreEqual(1, _flowchart.Variables.Count);
            var converted = (AtMycelia.Hyphlow.Particle)_block.EventHandler;
            Assert.AreSame(_flowchart.Variables[0], converted.Output.Variable);
        }

        [Test]
        public void Particle_CarriesOverFlagsAndTheVariableItReferenced()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Particle>();
            SetField(legacy, "FireOn", 2);
            var holder = GiveLegacyVariable<GameObjectVariable>("hitGo", 5);
            SetObject(legacy, "GOcolliderVar", holder);

            MigrateEverything();

            var converted = (AtMycelia.Hyphlow.Particle)_block.EventHandler;
            Assert.IsTrue(holder == null, "The legacy variable is converted in the next step");
            Assert.AreEqual(AtMycelia.Hyphlow.Particle.ParticleMessageFlags.OnParticleTrigger,
                converted.FireOn);
            Assert.IsInstanceOf<GameObjectMuscariable>(converted.Output.Variable);
            Assert.AreEqual("hitGo", converted.Output.Variable.Key);
        }

        [Test]
        public void InputAction_CarriesOverTheOutputVariable()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.InputActionEventHandler>();
            var holder = GiveLegacyVariable<FloatVariable>("move", 4);
            SetObject(legacy, "variable", holder);

            MigrateEverything();

            var converted = (AtMycelia.Hyphlow.InputActionEventHandler)_block.EventHandler;
            Assert.IsNotNull(converted.Output.Variable);
            Assert.AreEqual("move", converted.Output.Variable.Key);
        }

        [Test]
        public void EndEdit_CarriesOverTheInputField()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.EndEdit>();
            var field = _fcHolder.AddComponent<UnityEngine.UI.InputField>();
            SetObject(legacy, "targetInputField", field);

            Migrate();

            Assert.AreSame(field, ObjectAt(_block, "_hyphandler._target._data._value"));
        }

        [Test]
        public void Slider_CarriesOverTheSliderAndTheOutputVariable()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.SliderChanged>();
            var slider = _fcHolder.AddComponent<UnityEngine.UI.Slider>();
            SetObject(legacy, "targetSlider", slider);
            var output = GiveLegacyVariable<FloatVariable>("volume", 6);
            SetObject(legacy, "outFloatVariable", output);

            MigrateEverything();

            var converted = (SliderChanged)_block.EventHandler;
            Assert.AreSame(slider, ObjectAt(_block, "_hyphandler._target._data._value"));
            Assert.AreEqual("volume", converted.Output.Variable.Key);
        }

        [Test]
        public void Toggle_CarriesOverTheToggleAndTheStateVariable()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.ToggleChanged>();
            var toggle = _fcHolder.AddComponent<UnityEngine.UI.Toggle>();
            SetObject(legacy, "targetToggle", toggle);
            var state = GiveLegacyVariable<BooleanVariable>("isOn", 7);
            SetObject(legacy, "toggleState", state);

            MigrateEverything();

            var converted = (ToggleChanged)_block.EventHandler;
            Assert.AreSame(toggle, ObjectAt(_block, "_hyphandler._target._data._value"));
            Assert.AreEqual("isOn", converted.Output.Variable.Key);
        }

        [Test]
        public void InputFieldTextChanged_CarriesOverTheHolderAndOutputVariables()
        {
            // The legacy handler's Awake throws when it has no holder yet
            LogAssert.Expect(LogType.Exception, new Regex("NullReferenceException"));
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.InputFieldTextChanged>();
            var fieldObject = new GameObject("LegacyHandlerConverterTests_Field");
            try
            {
                var holder = GiveLegacyVariable<GameObjectVariable>("fieldGo", 8);
                holder.Value = fieldObject;
                var output = GiveLegacyVariable<StringVariable>("typed", 9);
                SetObject(legacy, "inputFieldHolder", holder);
                SetObject(legacy, "output", output);

                MigrateEverything();

                var converted = (InputFieldTextChanged)_block.EventHandler;
                Assert.AreEqual("typed", converted.Output.Variable.Key);
                var target = FieldOf<AnyVariableData>(converted, "_target");
                Assert.IsNotNull(target.VarRef);
                Assert.AreEqual("fieldGo", target.VarRef.Key);
            }
            finally
            {
                UnityObj.DestroyImmediate(fieldObject);
            }
        }

        [Test]
        public void ButtonClicked_CarriesOverItsTarget()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.ButtonClicked>();
            var buttonObject = new GameObject("LegacyHandlerConverterTests_Button");
            try
            {
                var target = new AnyVariableData();
                typeof(AtMycelia.Hyphlow.Legacy.ButtonClicked)
                    .GetField("_targetButton", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(legacy, target);
                target.SetFor(typeof(GameObject));
                target.BoxedValue = buttonObject;
                EditorUtility.SetDirty(legacy);

                Migrate();

                var converted = (ButtonClicked)_block.EventHandler;
                Assert.AreEqual(1, converted.Targets.Count);
                Assert.AreSame(buttonObject, converted.Targets[0].BoxedValue);
                Assert.IsFalse(converted.IncludeChildren);
            }
            finally
            {
                UnityObj.DestroyImmediate(buttonObject);
            }
        }

        [Test]
        public void ButtonInGroupClicked_BecomesAButtonClickedThatIncludesChildren()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.ButtonInGroupClicked>();
            var first = new GameObject("LegacyHandlerConverterTests_GroupA");
            var second = new GameObject("LegacyHandlerConverterTests_GroupB");
            try
            {
                var serialized = new SerializedObject(legacy);
                SerializedProperty parents = serialized.FindProperty("parents");
                parents.arraySize = 2;
                parents.GetArrayElementAtIndex(0).objectReferenceValue = first;
                parents.GetArrayElementAtIndex(1).objectReferenceValue = second;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                Migrate();

                var converted = (ButtonClicked)_block.EventHandler;
                Assert.IsTrue(converted.IncludeChildren);
                Assert.AreEqual(2, converted.Targets.Count);
                Assert.AreSame(first, converted.Targets[0].BoxedValue);
                Assert.AreSame(second, converted.Targets[1].BoxedValue);
            }
            finally
            {
                UnityObj.DestroyImmediate(first);
                UnityObj.DestroyImmediate(second);
            }
        }

        [Test]
        public void ButtonClicked_TargetStillInItsPreMigrationLiteralField_IsCarriedOver()
        {
            // Right after a scene or prefab loads, VariableData hasn't yet moved a literal out
            // of its old field (gameObjectVal)
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.ButtonClicked>();
            var literal = new GameObject("LegacyHandlerConverterTests_OldLiteral");
            try
            {
                var target = new AnyVariableData();
                typeof(AtMycelia.Hyphlow.Legacy.ButtonClicked)
                    .GetField("_targetButton", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(legacy, target);
                target.SetFor(typeof(GameObject));
                EditorUtility.SetDirty(legacy);
                SetObject(legacy, "_targetButton._data.gameObjectVal", literal);

                Migrate();

                var converted = (ButtonClicked)_block.EventHandler;
                Assert.AreSame(literal, converted.Targets[0].BoxedValue);
            }
            finally
            {
                UnityObj.DestroyImmediate(literal);
            }
        }

        [Test]
        public void Trigger_WatchTargetVariableStillInItsPreMigrationField_IsCarriedOver()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Trigger>();
            var target = new GameObject("LegacyHandlerConverterTests_OldVarTarget");
            try
            {
                var holder = GiveLegacyVariable<GameObjectVariable>("watched", 3);
                holder.Value = target;
                SetObject(legacy, "_toWatch.gameObjectRef", holder);

                MigrateEverything();

                var converted = (AtMycelia.Hyphlow.Trigger)_block.EventHandler;
                Assert.IsNotNull(converted.ToWatch.VarRef);
                Assert.AreEqual("watched", converted.ToWatch.VarRef.Key);
            }
            finally
            {
                UnityObj.DestroyImmediate(target);
            }
        }
        #endregion

        #region Settings still in the legacy handlers' pre-migration fields
        // The legacy handlers only move these in a delayed call, or not at all, so Hyphration
        // can find them there
        private static void SetOldTags(UnityObj legacy, params string[] tags)
        {
            var serialized = new SerializedObject(legacy);
            SerializedProperty old = serialized.FindProperty("tagFilter");
            old.arraySize = tags.Length;
            for (int i = 0; i < tags.Length; i++)
            {
                old.GetArrayElementAtIndex(i).stringValue = tags[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssertTags(VarDataTagFilter filter, params string[] expected)
        {
            Assert.AreEqual(expected.Length, filter.Filters.Count);
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], filter.Filters[i].Value);
            }
        }

        private void AssertOutputRefersTo(Variable variable)
        {
            var serialized = new SerializedObject(_block);
            Assert.AreEqual((int)variable.ItemId,
                serialized.FindProperty("_hyphandler._output._itemId").intValue);
            Assert.AreSame(_flowchart,
                serialized.FindProperty("_hyphandler._output._owningSource").objectReferenceValue);
        }

        [Test]
        public void Particle_TagsInTheOldField_AreCarriedOver()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Particle>();
            SetOldTags(legacy, "Player", "Enemy");

            Migrate();

            var converted = (AtMycelia.Hyphlow.Particle)_block.EventHandler;
            AssertTags(converted.TagFilter, "Player", "Enemy");
        }

        [Test]
        public void Collision_TagsAndOutputInTheOldFields_AreCarriedOver()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Collision>();
            SetOldTags(legacy, "Player", "Enemy");
            var output = GiveLegacyVariable<CollisionVariable>("hit", 11);
            SetObject(legacy, "collisionVar", output);

            Migrate();

            var converted = (AtMycelia.Hyphlow.Collision)_block.EventHandler;
            AssertTags(converted.TagFilter, "Player", "Enemy");
            AssertOutputRefersTo(output);
        }

        [Test]
        public void Trigger_TagsAndOutputInTheOldFields_AreCarriedOver()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.Trigger>();
            SetOldTags(legacy, "Enemy");
            var output = GiveLegacyVariable<ColliderVariable>("hit", 12);
            SetObject(legacy, "colliderVar", output);

            Migrate();

            var converted = (AtMycelia.Hyphlow.Trigger)_block.EventHandler;
            AssertTags(converted.TagFilter, "Enemy");
            AssertOutputRefersTo(output);
        }

        [Test]
        public void MessageReceived_MessageInTheOldField_IsCarriedOver()
        {
            var legacy = GiveLegacy<AtMycelia.Hyphlow.Legacy.MessageReceived>();
            var serialized = new SerializedObject(legacy);
            serialized.FindProperty("_oldMessage").stringValue = "Ping";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Migrate();

            Assert.AreEqual("Ping", _block.EventHandler.GetSummary());
        }
        #endregion
    }
}
