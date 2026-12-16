using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.MyceliariumInt;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;
using Matrix4x4Property = AtMycelia.Hyphlow.Legacy.Matrix4x4Property;

namespace VScriptingTests.Commands
{
    public class Matrix4x4PropertyTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private Matrix4x4Property _command;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Matrix4x4PropertyTests");
            _flowchart = _go.AddComponent<Flowchart>();
            // Not Flowchart.AddCommand: its Undo steps bring test objects back after the run
            _command = _go.AddComponent<Matrix4x4Property>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
        }

        [Test]
        public void Set_Element_ChangesThatElementOnly()
        {
            Use(_flowchart.AddNewVariableOfContentType<float>("value", 5f));
            Configure(BaseVariableProperty.GetSet.Set, Matrix4x4Property.Property.M12);
            Data.Value = Matrix4x4.identity;

            _command.OnEnter();

            Matrix4x4 expected = Matrix4x4.identity;
            expected.m12 = 5f;
            Assert.AreEqual(expected, Data.Value);
        }

        [Test]
        public void MigratedVariable_KeepsItsReference()
        {
            var legacy = _go.AddComponent<FloatVariable>();
            legacy.Key = "Out";
            legacy.ItemId = 7;
            SetField("_oldInOutVar", legacy);
            _command.UpgradeLegacyData();
            Configure(BaseVariableProperty.GetSet.Get, Matrix4x4Property.Property.M00);
            Data.Value = Matrix4x4.Scale(new Vector3(3f, 1f, 1f));

            HyphrationMigrators.Migrate(_flowchart, new HyphrationLogEntry());
            _command.OnEnter();

            IVariable migrated = Reference.Variable;
            Assert.IsInstanceOf<NumberMuscariable>(migrated);
            Assert.AreEqual(3.0, migrated.BoxedValue);
        }

        [Test]
        public void FungusMatrixData_CarriesOver()
        {
            var data = new Matrix4x4Data { matrix4x4Val = Matrix4x4.Scale(Vector3.one * 2f) };

            typeof(Matrix4x4Data)
                .GetMethod("DoBackwardsCompatibility", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(data, null);

            Assert.AreEqual(Matrix4x4.Scale(Vector3.one * 2f), data.Value);
        }

        private Matrix4x4Data Data => (Matrix4x4Data)FindField("_matrix4x4Data").GetValue(_command);

        private VariableReference Reference =>
            (VariableReference)FindField("_inOutRef").GetValue(_command);

        private void Use(IVariable variable)
        {
            Reference.Variable = variable;
        }

        private void Configure(BaseVariableProperty.GetSet getOrSet, Matrix4x4Property.Property property)
        {
            _command.getOrSet = getOrSet;
            SetField("_property", property);
        }

        private void SetField(string fieldName, object value)
        {
            FindField(fieldName).SetValue(_command, value);
        }

        private static FieldInfo FindField(string fieldName)
        {
            return typeof(Matrix4x4Property).GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
        }
    }
}
