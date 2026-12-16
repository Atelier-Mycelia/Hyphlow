using System.Collections;
using System.Reflection;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;
using GetSet = AtMycelia.Hyphlow.BaseVariableProperty.GetSet;

namespace VScriptingTests.FlowchartLifecycle
{
    /// <summary>
    /// Covers the plain C# Property commands running in a Block.
    /// </summary>
    public class PropertyHyphommandTests
    {
        private GameObject _go;
        private GameObject _targetGo;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("PropertyHyphommandTests_Flowchart");
            _targetGo = new GameObject("PropertyHyphommandTests_Target");
            _flowchart = _go.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
            UnityObj.DestroyImmediate(_targetGo);
            Flowchart.ResetStaticsForTest();
        }

        private static object Get(object target, System.Type declarer, string field)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            return declarer.GetField(field, flags).GetValue(target);
        }

        private TransformProperty MakeTransform(GetSet getOrSet, TransformProperty.Property property,
            IVariable inOut)
        {
            var command = new TransformProperty();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(InOutPropertyHyphommand).GetField("_getOrSet", flags).SetValue(command, getOrSet);
            typeof(TransformProperty).GetField("_property", flags).SetValue(command, property);
            ((TransformData)Get(command, typeof(TransformProperty), "_transformData")).Value =
                _targetGo.transform;
            ((VariableReference)Get(command, typeof(TransformProperty), "_inOutVar")).Variable = inOut;
            _block.Add(command, triggerSignals: false);
            return command;
        }

        private IEnumerator Run()
        {
            bool done = false;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);
            for (int frame = 0; frame < 30 && !done; frame++)
            {
                yield return null;
            }

            Assert.IsTrue(done, "The Block didn't finish");
        }

        [UnityTest]
        public IEnumerator Transform_Get_PutsThePropertyIntoTheVariable()
        {
            _targetGo.transform.position = new Vector3(1f, 2f, 3f);
            var result = (IVariable<Vector3>)_flowchart.AddNewVariableOfContentType<Vector3>(
                "result", Vector3.zero);
            MakeTransform(GetSet.Get, TransformProperty.Property.Position, result);

            yield return Run();

            Assert.AreEqual(new Vector3(1f, 2f, 3f), result.Value);
        }

        [UnityTest]
        public IEnumerator Transform_Set_WritesTheVariableToTheTarget()
        {
            var scale = _flowchart.AddNewVariableOfContentType<Vector3>("scale", new Vector3(2f, 3f, 4f));
            MakeTransform(GetSet.Set, TransformProperty.Property.LocalScale, scale);

            yield return Run();

            Assert.AreEqual(new Vector3(2f, 3f, 4f), _targetGo.transform.localScale);
        }

        [UnityTest]
        public IEnumerator Transform_SettingAReadOnlyProperty_LogsAndContinues()
        {
            var count = _flowchart.AddNewVariableOfContentType<int>("count", 5);
            TransformProperty command = MakeTransform(GetSet.Set,
                TransformProperty.Property.ChildCount, count);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("read-only"));

            yield return Run();

            Assert.AreEqual("Error: ChildCount is read-only", command.GetSummary());
        }
    }
}
