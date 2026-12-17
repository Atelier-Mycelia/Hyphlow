using System.Collections.Generic;
using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FCWindowOperations
{
    /// <summary>
    /// Covers the old Block Inspector's Callers list, which has to see plain C# Commands too.
    /// </summary>
    public class BlockCallersTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private Block _caller;
        private Block _target;
        private Block _bystander;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("BlockCallersTests_Flowchart");
            _flowchart = _go.AddComponent<Flowchart>();
            _caller = _flowchart.CreateBlock(Vector2.zero) as Block;
            _caller.BlockName = "Caller";
            _target = _flowchart.CreateBlock(Vector2.zero) as Block;
            _target.BlockName = "Target";
            _bystander = _flowchart.CreateBlock(Vector2.zero) as Block;
            _bystander.BlockName = "Bystander";
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
            _go = null;
        }

        private static void Set(object target, string field, object value)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            target.GetType().GetField(field, flags).SetValue(target, value);
        }

        private static object Get(object target, string field)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            return target.GetType().GetField(field, flags).GetValue(target);
        }

        [Test]
        public void CallCommand_ShowsUpAsACallerOfItsTarget()
        {
            var call = new Call();
            ((BlockReference)Get(call, "_targetBlockReference")).Block = _target;
            _caller.Add(call, triggerSignals: false);

            List<string> callers = BlockEditor.FindCallerNames(_target);

            Assert.AreEqual(1, callers.Count);
            Assert.AreEqual(call.LocationIdentifier, callers[0]);
            Assert.IsEmpty(BlockEditor.FindCallerNames(_bystander));
        }

        [Test]
        public void StopBlockCommand_WithNoFlowchartSet_ShowsUpAsACallerOfItsTarget()
        {
            var stop = new StopBlock();
            ((StringData)Get(stop, "_blockName")).Value = "Target";
            _caller.Add(stop, triggerSignals: false);

            List<string> callers = BlockEditor.FindCallerNames(_target);

            Assert.AreEqual(1, callers.Count);
            Assert.AreEqual(stop.LocationIdentifier, callers[0]);
            Assert.IsEmpty(BlockEditor.FindCallerNames(_bystander));
        }

        [Test]
        public void LegacyCallCommand_IsListedOnlyOnce()
        {
            var legacyCall = _go.AddComponent<AtMycelia.Hyphlow.Legacy.Call>();
            ((BlockReference)Get(legacyCall, "_targetBlockReference")).Block = _target;
            _caller.Add(legacyCall, triggerSignals: false);

            Assert.AreEqual(1, BlockEditor.FindCallerNames(_target).Count);
        }
    }
}
