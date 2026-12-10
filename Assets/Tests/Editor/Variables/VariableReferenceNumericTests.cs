using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.VariableOperations
{
    /// <summary>
    /// Reading a number must work whatever numeric type the variable stores. Number variables,
    /// which Hyphration turns ints and floats into, store doubles.
    /// </summary>
    public class VariableReferenceNumericTests
    {
        private GameObject _go;
        private Flowchart _flowchart;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("VariableReferenceNumericTests");
            _flowchart = _go.AddComponent<Flowchart>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
        }

        [Test]
        public void GetFloat_FromNumberVariable()
        {
            var reference = ReferenceTo(_flowchart.AddNewVariableOfContentType<double>("n", 2.5));

            Assert.AreEqual(2.5f, reference.GetValue<float>());
        }

        [Test]
        public void GetInt_FromNumberVariable()
        {
            var reference = ReferenceTo(_flowchart.AddNewVariableOfContentType<double>("n", 4.0));

            Assert.AreEqual(4, reference.GetValue<int>());
        }

        [Test]
        public void GetFloat_FromIntVariable()
        {
            var reference = ReferenceTo(_flowchart.AddNewVariableOfContentType<int>("i", 3));

            Assert.AreEqual(3f, reference.GetValue<float>());
        }

        private static VariableReference ReferenceTo(IVariable variable)
        {
            return new VariableReference { Variable = variable };
        }
    }
}
