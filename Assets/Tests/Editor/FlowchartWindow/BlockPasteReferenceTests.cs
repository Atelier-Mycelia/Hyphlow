using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Pasted Blocks must keep the object references nested in [SerializeReference] data, both
    /// when the source still exists (copy) and when it's gone by the time of pasting (cut).
    /// </summary>
    public class BlockPasteReferenceTests
    {
        private FakeFlowchartHost _host;
        private Flowchart _flowchart;
        private Block _source;
        private GameObject _referenced;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeFlowchartHost();
            _host.Init();
            _flowchart = _host.Flowchart;
            _source = _flowchart.CreateBlock(Vector2.zero) as Block;
            _source.BlockName = "Source";
            _referenced = new GameObject("BlockPasteReferenceTests_Referenced");
        }

        [TearDown]
        public void TearDown()
        {
            _host.Dispose();
            UnityObj.DestroyImmediate(_referenced);
        }

        // DummyCommand takes the default paste path
        [TestCase(false)]
        [TestCase(true)]
        public void Command_KeepsNestedReference(bool cut)
        {
            var command = (DummyCommand)_flowchart.AddCommand(typeof(DummyCommand), _source);
            PointAtReferenced(GetField<AnyVariableData>(command, "_anyVariableData"));

            Block pasted = CopyAndPaste(cut);

            var pastedCommand = (DummyCommand)pasted.CommandList[0];
            AssertPointsAtReferenced(GetField<AnyVariableData>(pastedCommand, "_anyVariableData"));
        }

        // AtMycelia.Hyphlow.Legacy.SetVariable asks for a non-standard paste
        [TestCase(false)]
        [TestCase(true)]
        public void NonStandardPasteCommand_KeepsNestedReference(bool cut)
        {
            var command = (AtMycelia.Hyphlow.Legacy.SetVariable)_flowchart.AddCommand(typeof(AtMycelia.Hyphlow.Legacy.SetVariable), _source);
            PointAtReferenced(GetField<AnyVariableAndDataPair>(command, "_anyVar").Data);

            Block pasted = CopyAndPaste(cut);

            var pastedCommand = (AtMycelia.Hyphlow.Legacy.SetVariable)pasted.CommandList[0];
            AssertPointsAtReferenced(GetField<AnyVariableAndDataPair>(pastedCommand, "_anyVar").Data);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LegacyEventHandler_KeepsNestedReference(bool cut)
        {
            var handler = _flowchart.gameObject.AddComponent<AtMycelia.Hyphlow.Legacy.ButtonClicked>();
            var target = new AnyVariableData();
            PointAtReferenced(target);
            SetField(handler, "_targetButton", target);
            _source.EventHandler = handler;

            Block pasted = CopyAndPaste(cut);

            Assert.AreNotSame(handler, pasted.EventHandler);
            AssertPointsAtReferenced(GetField<AnyVariableData>(pasted.EventHandler, "_targetButton"));
        }

        // The variable's owner is a reference nested the same way, though to a Flowchart
        [TestCase(false)]
        [TestCase(true)]
        public void NonStandardPasteCommand_KeepsNestedVariableReference(bool cut)
        {
            var variable = _flowchart.AddNewVariableOfContentType<GameObject>("go", _referenced);
            var command = (AtMycelia.Hyphlow.Legacy.SetVariable)_flowchart.AddCommand(typeof(AtMycelia.Hyphlow.Legacy.SetVariable), _source);
            GetField<AnyVariableAndDataPair>(command, "_anyVar").Data.VarRef = variable;

            Block pasted = CopyAndPaste(cut);

            var pastedCommand = (AtMycelia.Hyphlow.Legacy.SetVariable)pasted.CommandList[0];
            Assert.AreSame(variable, GetField<AnyVariableAndDataPair>(pastedCommand, "_anyVar").Data.VarRef);
        }

        private void PointAtReferenced(AnyVariableData data)
        {
            data.SetFor(typeof(GameObject));
            data.BoxedValue = _referenced;
        }

        private void AssertPointsAtReferenced(AnyVariableData data)
        {
            Assert.IsNotNull(data);
            Assert.AreEqual(typeof(GameObject), data.ContentType);
            Assert.IsTrue(data.BoxedValue as GameObject == _referenced, "The reference was lost.");
        }

        private Block CopyAndPaste(bool cut)
        {
            var clipboard = new BlockClipboard(_host);
            clipboard.Copy(new IBlock[] { _source }, cut);
            if (cut)
            {
                DestroySource();
            }

            clipboard.Paste(Vector2.zero, true);

            Assert.AreEqual(1, _host.Created.Count);
            return (Block)_host.Created[0];
        }

        private void DestroySource()
        {
            if (_source.EventHandler is UnityObj legacyHandler)
            {
                UnityObj.DestroyImmediate(legacyHandler);
            }

            foreach (ICommand command in _source.CommandList)
            {
                UnityObj.DestroyImmediate(command as Command);
            }

            UnityObj.DestroyImmediate(_source);
        }

        private static T GetField<T>(object owner, string fieldName)
        {
            return (T)FindField(owner, fieldName).GetValue(owner);
        }

        private static void SetField(object owner, string fieldName, object value)
        {
            FindField(owner, fieldName).SetValue(owner, value);
        }

        private static FieldInfo FindField(object owner, string fieldName)
        {
            return owner.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        }
    }
}
