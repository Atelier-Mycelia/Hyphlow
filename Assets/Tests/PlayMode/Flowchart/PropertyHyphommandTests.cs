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

        private T Make<T>(GetSet getOrSet, object property, IVariable inOut)
            where T : InOutPropertyHyphommand, new()
        {
            var command = new T();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(InOutPropertyHyphommand).GetField("_getOrSet", flags).SetValue(command, getOrSet);
            typeof(T).GetField("_property", flags).SetValue(command, property);
            var reference = (VariableReference)typeof(T).GetProperty("InOutRef", flags).GetValue(command);
            reference.Variable = inOut;
            _block.Add(command, triggerSignals: false);
            return command;
        }

        private static TData Data<TData>(object command, string field)
        {
            return (TData)Get(command, command.GetType(), field);
        }

        // A Color isn't an object, so the change has to be stored back
        [UnityTest]
        public IEnumerator Color_Set_ChangesTheTargetVariable()
        {
            var tint = _flowchart.AddNewVariableOfContentType<Color>("tint", Color.white);
            var alpha = _flowchart.AddNewVariableOfContentType<float>("alpha", 0.5f);
            ColorProperty command = Make<ColorProperty>(GetSet.Set, ColorProperty.Property.A, alpha);
            Data<ColorData>(command, "_colorData").VarRef = tint;

            yield return Run();

            Assert.AreEqual(new Color(1f, 1f, 1f, 0.5f), (Color)tint.BoxedValue);
        }

        [UnityTest]
        public IEnumerator Vector3_Get_ReadsAValueGivenDirectly()
        {
            var x = _flowchart.AddNewVariableOfContentType<float>("x", 0f);
            Vector3Property command = Make<Vector3Property>(GetSet.Get, Vector3Property.Property.X, x);
            Data<Vector3Data>(command, "_vector3Data").Value = new Vector3(7f, 0f, 0f);

            yield return Run();

            Assert.AreEqual(7f, (float)x.BoxedValue);
        }

        [UnityTest]
        public IEnumerator Rigidbody_Set_ChangesTheBody()
        {
            var body = _targetGo.AddComponent<Rigidbody>();
            var mass = _flowchart.AddNewVariableOfContentType<float>("mass", 5f);
            RigidbodyProperty command = Make<RigidbodyProperty>(GetSet.Set,
                RigidbodyProperty.Property.Mass, mass);
            Data<RigidbodyThreeDData>(command, "_rigidbodyData").Value = body;

            yield return Run();

            Assert.AreEqual(5f, body.mass);
        }

        [UnityTest]
        public IEnumerator PhysicsBody_TwoD_SetsTheTwoDimensionalBody()
        {
            var body = _targetGo.AddComponent<Rigidbody2D>();
            var scale = _flowchart.AddNewVariableOfContentType<float>("scale", 3f);
            var command = new PhysicsBodyProperty();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(InOutPropertyHyphommand).GetField("_getOrSet", flags).SetValue(command, GetSet.Set);
            typeof(PhysicsBodyProperty).GetField("_dimension", flags)
                .SetValue(command, PhysicsBodyProperty.Dimension.TwoD);
            typeof(PhysicsBodyProperty).GetField("_property2D", flags)
                .SetValue(command, Rigidbody2DProperty.Property.GravityScale);
            Data<RigidbodyTwoDData>(command, "_rigidbody2DData").Value = body;
            ((VariableReference)Get(command, typeof(RigidbodyPropertyHyphommand), "_inOutRef")).Variable = scale;
            _block.Add(command, triggerSignals: false);

            yield return Run();

            Assert.AreEqual(3f, body.gravityScale);
        }
    }
}
