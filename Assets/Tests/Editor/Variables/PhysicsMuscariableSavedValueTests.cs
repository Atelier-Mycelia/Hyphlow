using System.Reflection;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.Variables
{
    /// <summary>
    /// Physics variables keep their reference in two fields, and some saved data (such as the
    /// Defender sample's cannon) only fills the shared one.
    /// </summary>
    public class PhysicsMuscariableSavedValueTests
    {
        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("PhysicsMuscariableSavedValueTests");
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
        }

        [Test]
        public void Rigidbody2D_SavedInTheSharedFieldOnly_SurvivesRecordingTheStartValue()
        {
            AssertSurvives(new RigidbodyTwoDMuscariable(), _go.AddComponent<Rigidbody2D>());
        }

        [Test]
        public void Rigidbody_SavedInTheSharedFieldOnly_SurvivesRecordingTheStartValue()
        {
            AssertSurvives(new RigidbodyThreeDMuscariable(), _go.AddComponent<Rigidbody>());
        }

        [Test]
        public void Collider2D_SavedInTheSharedFieldOnly_SurvivesRecordingTheStartValue()
        {
            AssertSurvives(new ColliderTwoDMuscariable(), _go.AddComponent<BoxCollider2D>());
        }

        [Test]
        public void Collider_SavedInTheSharedFieldOnly_SurvivesRecordingTheStartValue()
        {
            AssertSurvives(new ColliderThreeDMuscariable(), _go.AddComponent<BoxCollider>());
        }

        private static void AssertSurvives<T>(Muscariable<T> variable, T saved) where T : Component
        {
            typeof(Muscariable<T>).GetField("_value", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(variable, saved);
            Assert.AreSame(saved, variable.Value);

            // What the VariableManager does as play starts
            variable.Init(variable.BoxedValue);

            Assert.AreSame(saved, variable.Value);
            Assert.AreSame(saved, variable.StartValue);
        }
    }
}
