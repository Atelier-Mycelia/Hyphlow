using System.Collections.Generic;
using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.MyceliariumInt;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;
using Legacy = AtMycelia.Hyphlow.Legacy;

namespace VScriptingTests.Infrastructure
{
    /// <summary>
    /// Covers turning legacy (MonoBehaviour) Commands into Hyphommands: which settings carry
    /// over, where the new ones end up in the Block, and what happens to the legacy components.
    /// </summary>
    public class LegacyCommandConverterTests
    {
        private GameObject _fcHolder;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("LegacyCommandConverterTests_Flowchart");
            _flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
        }

        private T AddLegacy<T>() where T : Command
        {
            var legacy = _fcHolder.AddComponent<T>();
            _block.Add(legacy, triggerSignals: false);
            _block.UpdateIndentLevels();
            return legacy;
        }

        private void AddPoco(Hyphommand command)
        {
            _block.Add(command, triggerSignals: false);
            _block.UpdateIndentLevels();
        }

        private int Migrate(List<HyphrationMigration> log = null)
        {
            return LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false, log);
        }

        private static void SetPrivate(object target, string field, object value)
        {
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(target, value);
        }

        private static object GetPrivate(object target, string field)
        {
            return target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(target);
        }

        private SerializedProperty PocoProperty(int index, string path)
        {
            var serialized = new SerializedObject(_block);
            return serialized.FindProperty("_hyphommands").GetArrayElementAtIndex(index)
                .FindPropertyRelative(path);
        }

        [Test]
        public void ConvertsToTheSuccessor_AndDestroysTheLegacyComponent()
        {
            var legacy = AddLegacy<Legacy.Stop>();

            int converted = Migrate();

            Assert.AreEqual(1, converted);
            Assert.AreEqual(1, _block.CommandList.Count);
            Assert.IsInstanceOf<Stop>(_block.CommandList[0]);
            Assert.IsTrue(legacy == null, "The legacy component should be gone");
            Assert.AreSame(_block, _block.CommandList[0].ParentBlock);
        }

        [Test]
        public void CarriesOverTheSettings()
        {
            var legacy = AddLegacy<Legacy.Comment>();
            var serialized = new SerializedObject(legacy);
            serialized.FindProperty("_commenterName").stringValue = "Me";
            serialized.FindProperty("_commentText").stringValue = "Remember this";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Migrate();

            Assert.AreEqual("Me: Remember this", _block.CommandList[0].GetSummary());
        }

        [Test]
        public void KeepsEachCommandInItsPlace_AmongOthersThatStay()
        {
            AddLegacy<RecordingCommand>();
            AddLegacy<Legacy.Comment>();
            AddPoco(new RecordingHyphommand { label = "existing" });
            AddLegacy<Legacy.Stop>();
            AddLegacy<RecordingCommand>();

            Migrate();

            var types = new List<System.Type>();
            foreach (ICommand commandEl in _block.CommandList)
            {
                types.Add(commandEl.GetType());
            }
            CollectionAssert.AreEqual(new[]
            {
                typeof(RecordingCommand), typeof(Comment), typeof(RecordingHyphommand),
                typeof(Stop), typeof(RecordingCommand)
            }, types);
        }

        [Test]
        public void KeepsTheIdIndentAndEnabledState()
        {
            AddLegacy<Legacy.If>();
            Command inside = AddLegacy<Legacy.Comment>();
            AddLegacy<Legacy.End>();
            inside.Enabled = false;
            byte id = inside.ItemId;

            Migrate();

            ICommand converted = _block.CommandList[1];
            Assert.AreEqual(id, converted.ItemId);
            Assert.IsFalse(converted.Enabled);
            Assert.AreEqual(1, converted.IndentLevel);
        }

        [Test]
        public void FlowCommandsConvertTogether()
        {
            var ifCommand = AddLegacy<Legacy.If>();
            AddLegacy<RecordingCommand>();
            AddLegacy<Legacy.Else>();
            AddLegacy<RecordingCommand>();
            AddLegacy<Legacy.End>();
            var serialized = new SerializedObject(ifCommand);
            serialized.FindProperty("_anyOrAllConditions").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            int converted = Migrate();

            Assert.AreEqual(3, converted);
            Assert.IsInstanceOf<If>(_block.CommandList[0]);
            Assert.IsInstanceOf<Else>(_block.CommandList[2]);
            Assert.IsInstanceOf<End>(_block.CommandList[4]);
            Assert.AreEqual(1, PocoProperty(0, "_anyOrAllConditions").intValue);
            Assert.AreEqual(1, PocoProperty(0, "_conditions").arraySize);
            Assert.AreSame(_block.CommandList[4], ConditionHyphommand.FindMatchingEndCommand(_block.CommandList[0]));
        }

        [Test]
        public void FlowCommands_StayLegacy_WhenOneOfThemCantBeConverted()
        {
            AddLegacy<CustomLegacyIf>();
            AddLegacy<Legacy.End>();
            var log = new List<HyphrationMigration>();

            int converted = Migrate(log);

            Assert.AreEqual(0, converted);
            Assert.IsInstanceOf<Legacy.End>(_block.CommandList[1]);
            // The custom If has no successor, and the End has to wait for it
            Assert.AreEqual(2, log.Count);
            Assert.IsTrue(log[0].WasSkipped);
            Assert.IsTrue(log[1].WasSkipped);
        }

        [Test]
        public void CommandsOutsideTheFlowGroup_ConvertEvenThen()
        {
            AddLegacy<CustomLegacyIf>();
            AddLegacy<Legacy.Comment>();
            AddLegacy<Legacy.End>();

            Migrate();

            Assert.IsInstanceOf<Comment>(_block.CommandList[1]);
        }

        [Test]
        public void SubclassesOfLegacyCommands_AreLeftAlone()
        {
            var custom = AddLegacy<CustomLegacyIf>();

            int converted = Migrate();

            Assert.AreEqual(0, converted);
            Assert.AreSame(custom, _block.CommandList[0]);
        }

        [Test]
        public void CarriesOverAnOldDuration()
        {
            var legacy = AddLegacy<Legacy.Wait>();
            var serialized = new SerializedObject(legacy);
            serialized.FindProperty("durationOLD").floatValue = 3f;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Migrate();

            Assert.AreEqual(3f, PocoProperty(0, "_duration._value").floatValue);
        }

        [Test]
        public void CarriesOverTheDuration()
        {
            var legacy = AddLegacy<Legacy.Wait>();
            var duration = (FloatData)typeof(Legacy.Wait)
                .GetField("_duration", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(legacy);
            duration.Value = 4f;
            EditorUtility.SetDirty(legacy);

            Migrate();

            Assert.AreEqual("4 second(s)", _block.CommandList[0].GetSummary());
        }

        [Test]
        public void JumpKeepsItsTarget_AndAnOldLabelReferenceBecomesItsName()
        {
            var label = AddLegacy<Legacy.Label>();
            label.Key = "there";
            var jump = AddLegacy<Legacy.Jump>();
            var serialized = new SerializedObject(jump);
            serialized.FindProperty("targetLabelOLD").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Migrate();

            Assert.AreEqual("To there", _block.CommandList[1].GetSummary());
        }

        [Test]
        public void ALinkToALegacyVariable_SurvivesTheWholeMigration()
        {
            var legacyVar = _fcHolder.AddComponent<FloatVariable>();
            legacyVar.Key = "delay";
            legacyVar.ItemId = 77;
            legacyVar.Value = 2f;
            var listed = (List<Variable>)typeof(Flowchart)
                .GetField("_legacyVariables", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(_flowchart);
            listed.Add(legacyVar);

            var wait = AddLegacy<Legacy.Wait>();
            // Through a SerializedObject, as loading the data would do, so the move is queued
            var serializedWait = new SerializedObject(wait);
            serializedWait.FindProperty("_duration.floatRef").objectReferenceValue = legacyVar;
            serializedWait.ApplyModifiedPropertiesWithoutUndo();

            HyphrationMigrators.Migrate(_flowchart, new HyphrationLogEntry());

            Assert.IsInstanceOf<Wait>(_block.CommandList[0]);
            Assert.AreEqual("delay (2) second(s)", _block.CommandList[0].GetSummary());
        }

        [Test]
        public void SetVariable_KeepsItsVariableOperatorAndValue()
        {
            var variable = _flowchart.AddNewVariableOfContentType<int>("score", 0);
            variable.Key = "score";
            var legacy = AddLegacy<Legacy.SetVariable>();
            var pair = (AnyVariableAndDataPair)typeof(Legacy.SetVariable)
                .GetField("_anyVar", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(legacy);
            pair.LhsVariable = variable;
            pair.Data.SetFor(variable.GetType(), variable.ContentType);
            pair.Data.BoxedValue = 3;
            var serialized = new SerializedObject(legacy);
            serialized.FindProperty("_setOperator").intValue = (int)SetOperator.Add;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            string before = legacy.GetSummary();

            Migrate();

            Assert.IsInstanceOf<SetVariable>(_block.CommandList[0]);
            Assert.AreEqual(before, _block.CommandList[0].GetSummary());
            StringAssert.Contains("score", before);
        }

        [Test]
        public void ResetKeepsItsChoices()
        {
            var legacy = AddLegacy<Legacy.Reset>();
            var serialized = new SerializedObject(legacy);
            serialized.FindProperty("resetVariables").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Migrate();

            Assert.IsFalse(PocoProperty(0, "_resetVariables").boolValue);
            Assert.IsTrue(PocoProperty(0, "_resetCommands").boolValue);
        }

        [Test]
        public void RandomCommandsKeepTheirVariableAndRange()
        {
            var variable = _flowchart.AddNewVariableOfContentType<int>("roll", 0);
            variable.Key = "roll";
            var legacy = AddLegacy<Legacy.RandomInteger>();
            // Data only gets made on loading, so a fresh component has none
            var reference = new VariableReference();
            reference.Variable = variable;
            SetPrivate(legacy, "_variable", reference);
            SetPrivate(legacy, "_minValue", new IntegerData(2));
            SetPrivate(legacy, "_maxValue", new IntegerData(9));
            string before = legacy.GetSummary();

            Migrate();

            Assert.IsInstanceOf<RandomInteger>(_block.CommandList[0]);
            Assert.AreEqual(before, _block.CommandList[0].GetSummary());
            StringAssert.Contains("between 2 and 9", before);
        }

        [Test]
        public void StringCommandsKeepTheirVariablesAndText()
        {
            var text = _flowchart.AddNewVariableOfContentType<string>("text", "");
            text.Key = "text";
            var number = _flowchart.AddNewVariableOfContentType<float>("number", 0f);
            number.Key = "number";

            var parse = AddLegacy<Legacy.StringToFloat>();
            SetPrivate(parse, "input", new StringData("1.5"));
            var output = new VariableReference();
            output.Variable = number;
            SetPrivate(parse, "_output", output);

            var toString = AddLegacy<Legacy.ToString>();
            var target = new VariableReference();
            target.Variable = number;
            var out2 = new VariableReference();
            out2.Variable = text;
            SetPrivate(toString, "_targetVariable", target);
            SetPrivate(toString, "_outValue", out2);
            string before = toString.GetSummary();

            Migrate();

            var parsed = (StringToFloat)_block.CommandList[0];
            Assert.AreEqual("1.5", ((StringData)GetPrivate(parsed, "_input")).Value);
            Assert.AreSame(number, ((VariableReference)GetPrivate(parsed, "_output")).Variable);
            Assert.IsInstanceOf<ToString>(_block.CommandList[1]);
            Assert.AreEqual(before, _block.CommandList[1].GetSummary());
        }

        [Test]
        public void CallAndSendMessageKeepTheirSettings()
        {
            var target = _flowchart.CreateBlock(Vector2.zero) as Block;
            target.BlockName = "Elsewhere";

            var call = AddLegacy<Legacy.Call>();
            var reference = new BlockReference();
            reference.Block = target;
            SetPrivate(call, "_targetBlockReference", reference);
            SetPrivate(call, "_startLabel", new StringData("go"));
            SetPrivate(call, "_startIndex", new IntegerData(3));
            SetPrivate(call, "_callMode", CallMode.Continue);

            var send = AddLegacy<Legacy.SendMessage>();
            SetPrivate(send, "messageTarget", MessageTarget.AllFlowcharts);
            SetPrivate(send, "_message", new StringData("Ping"));
            string callSummary = call.GetSummary();

            Migrate();

            var converted = (Call)_block.CommandList[0];
            Assert.AreSame(target, ((BlockReference)GetPrivate(converted, "_targetBlockReference")).Block);
            Assert.AreEqual("go", ((StringData)GetPrivate(converted, "_startLabel")).Value);
            Assert.AreEqual(3, ((IntegerData)GetPrivate(converted, "_startIndex")).Value);
            Assert.AreEqual(CallMode.Continue, GetPrivate(converted, "_callMode"));
            Assert.AreEqual(callSummary, converted.GetSummary());

            var message = (SendMessage)_block.CommandList[1];
            Assert.AreEqual(MessageTarget.AllFlowcharts, GetPrivate(message, "_messageTarget"));
            Assert.AreEqual("Ping", ((StringData)GetPrivate(message, "_message")).Value);
        }

#if ENABLE_INPUT_SYSTEM
        [Test]
        public void WaitForInputActionKeepsItsDurationAndActions()
        {
            var legacy = AddLegacy<Legacy.WaitForInputAction>();
            SetPrivate(legacy, "_duration", new FloatData(4f));
            SetPrivate(legacy, "_enableActionIfNeeded", new BooleanData(false));

            Migrate();

            var converted = (WaitForInputAction)_block.CommandList[0];
            Assert.AreEqual(4f, ((FloatData)GetPrivate(converted, "_duration")).Value);
            Assert.IsFalse(((BooleanData)GetPrivate(converted, "_enableActionIfNeeded")).Value);
            Assert.AreEqual(1, ((List<ObjectData>)GetPrivate(converted, "_inputActionRefs")).Count);
        }
#endif

        [Test]
        public void TransformPropertyKeepsItsDirectionPropertyAndLinks()
        {
            var position = _flowchart.AddNewVariableOfContentType<Vector3>("position", Vector3.zero);
            position.Key = "position";
            var moved = new GameObject("Moved");
            moved.transform.SetParent(_fcHolder.transform);

            var legacy = AddLegacy<Legacy.TransformProperty>();
            legacy.getOrSet = BaseVariableProperty.GetSet.Set;
            SetPrivate(legacy, "_property", Legacy.TransformProperty.Property.LocalScale);
            SetPrivate(legacy, "_transformData", new TransformData { Value = moved.transform });
            var reference = new VariableReference();
            reference.Variable = position;
            SetPrivate(legacy, "_inOutVar", reference);
            string before = legacy.GetSummary();

            Migrate();

            var converted = (TransformProperty)_block.CommandList[0];
            Assert.AreEqual(before, converted.GetSummary());
            Assert.AreEqual(TransformProperty.Property.LocalScale, GetPrivate(converted, "_property"));
            Assert.AreSame(position, ((VariableReference)GetPrivate(converted, "_inOutVar")).Variable);
            StringAssert.Contains("Set LocalScale", before);
        }

        [Test]
        public void CountMigratable_CountsWhatMigrateWouldConvert()
        {
            AddLegacy<Legacy.Stop>();
            AddLegacy<Legacy.Quit>();
            AddLegacy<RecordingCommand>();

            Assert.AreEqual(2, LegacyCommandConverter.CountMigratable(_flowchart));
            Migrate();
            Assert.AreEqual(0, LegacyCommandConverter.CountMigratable(_flowchart));
        }

        [Test]
        public void ReportsEachConversionInTheLog()
        {
            AddLegacy<Legacy.Stop>();
            var log = new List<HyphrationMigration>();

            Migrate(log);

            Assert.AreEqual(1, log.Count);
            Assert.AreEqual(LegacyCommandConverter.MigrationKind, log[0].Kind);
            Assert.AreEqual("Stop (legacy)", log[0].FromType);
            Assert.AreEqual("Stop (Hyphommand)", log[0].ToType);
            Assert.IsFalse(log[0].WasSkipped);
        }
    }
}
