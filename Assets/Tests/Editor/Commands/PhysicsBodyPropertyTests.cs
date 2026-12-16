using System.Reflection;
using System.Text.RegularExpressions;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.MyceliariumInt;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;
using RigidbodyProperty = AtMycelia.Hyphlow.Legacy.RigidbodyProperty;
using Rigidbody2DProperty = AtMycelia.Hyphlow.Legacy.Rigidbody2DProperty;
using PhysicsBodyProperty = AtMycelia.Hyphlow.Legacy.PhysicsBodyProperty;

namespace VScriptingTests.Commands
{
    public class PhysicsBodyPropertyTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private PhysicsBodyProperty _command;
        private Rigidbody _body;
        private Rigidbody2D _body2D;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("PhysicsBodyPropertyTests");
            _flowchart = _go.AddComponent<Flowchart>();
            // Not Flowchart.AddCommand: it records Undo steps, and when the test runner rolls
            // those back, destroyed test objects return to whatever scene is open
            _command = _go.AddComponent<PhysicsBodyProperty>();

            // One GameObject can't hold both kinds of body
            _body = new GameObject("Body").AddComponent<Rigidbody>();
            _body2D = new GameObject("Body2D").AddComponent<Rigidbody2D>();
            GetField<RigidbodyThreeDData>("_rigidbodyData").Value = _body;
            GetField<RigidbodyTwoDData>("_rigidbody2DData").Value = _body2D;
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
            UnityObj.DestroyImmediate(_body.gameObject);
            UnityObj.DestroyImmediate(_body2D.gameObject);
        }

        [Test]
        public void Set_ThreeD_ChangesBody()
        {
            Use(_flowchart.AddNewVariableOfContentType<float>("mass", 5f));
            Configure(BaseVariableProperty.GetSet.Set, RigidbodyProperty.Property.Mass);

            _command.OnEnter();

            Assert.AreEqual(5f, _body.mass);
        }

        [Test]
        public void Set_TwoD_ConvertsVector3ToVector2()
        {
            Use(_flowchart.AddNewVariableOfContentType<Vector3>("com", new Vector3(1f, 2f, 3f)));
            Configure(BaseVariableProperty.GetSet.Set, Rigidbody2DProperty.Property.CenterOfMass);

            _command.OnEnter();

            Assert.AreEqual(new Vector2(1f, 2f), _body2D.centerOfMass);
        }

        [Test]
        public void Set_FloatPropertyFromIntVariable_Converts()
        {
            Use(_flowchart.AddNewVariableOfContentType<int>("gravity", 3));
            Configure(BaseVariableProperty.GetSet.Set, Rigidbody2DProperty.Property.GravityScale);

            _command.OnEnter();

            Assert.AreEqual(3f, _body2D.gravityScale);
        }

        [Test]
        public void Get_FloatPropertyIntoIntVariable_Converts()
        {
            var output = _flowchart.AddNewVariableOfContentType<int>("mass", 0);
            Use(output);
            _body.mass = 7f;
            Configure(BaseVariableProperty.GetSet.Get, RigidbodyProperty.Property.Mass);

            _command.OnEnter();

            Assert.AreEqual(7, output.BoxedValue);
        }

        [Test]
        public void Set_RotationFromVector3_TreatsItAsEulerAngles()
        {
            Use(_flowchart.AddNewVariableOfContentType<Vector3>("angles", new Vector3(0f, 90f, 0f)));
            Configure(BaseVariableProperty.GetSet.Set, RigidbodyProperty.Property.Rotation);

            _command.OnEnter();

            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), _body.rotation), 0.1f);
        }

        // "Vector" is the type people can actually create, and it's a Vector4 underneath
        [Test]
        public void Rotation_RoundTripsThroughTheVectorVariable()
        {
            var vector = _flowchart.AddNewVariableOfContentType<Vector4>("angles",
                new Vector4(0f, 90f, 0f, 0f));
            Assert.IsInstanceOf<VectorMuscariable>(vector);
            Use(vector);
            Configure(BaseVariableProperty.GetSet.Set, RigidbodyProperty.Property.Rotation);

            _command.OnEnter();
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), _body.rotation), 0.1f);

            _body.rotation = Quaternion.Euler(0f, 45f, 0f);
            Configure(BaseVariableProperty.GetSet.Get, RigidbodyProperty.Property.Rotation);
            _command.OnEnter();
            Assert.AreEqual(45f, ((Vector4)vector.BoxedValue).y, 0.1f);
        }

        [Test]
        public void MigratedQuaternionVariable_KeepsItsReferenceAndRotation()
        {
            var legacy = _go.AddComponent<QuaternionVariable>();
            legacy.Key = "Facing";
            legacy.ItemId = 7;
            legacy.Value = Quaternion.Euler(0f, 90f, 0f);
            SetField("_oldInOutVar", legacy);
            _command.UpgradeLegacyData();
            Configure(BaseVariableProperty.GetSet.Set, RigidbodyProperty.Property.Rotation);

            HyphrationMigrators.Migrate(_flowchart, new HyphrationLogEntry());
            _command.OnEnter();

            Assert.IsInstanceOf<QuaternionMuscariable>(GetField<VariableReference>("_inOutVar").Variable);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0f, 90f, 0f), _body.rotation), 0.1f);
        }

        [Test]
        public void Set_MismatchedType_LogsErrorAndLeavesBodyAlone()
        {
            Use(_flowchart.AddNewVariableOfContentType<bool>("wrong", true));
            Configure(BaseVariableProperty.GetSet.Set, RigidbodyProperty.Property.Mass);
            float massBefore = _body.mass;

            LogAssert.Expect(LogType.Error, new Regex("needs a Single variable"));
            _command.OnEnter();

            Assert.AreEqual(massBefore, _body.mass);
        }

        [Test]
        public void Set_ReadOnlyProperty_LogsError()
        {
            Use(_flowchart.AddNewVariableOfContentType<Vector3>("com", Vector3.one));
            Configure(BaseVariableProperty.GetSet.Set, RigidbodyProperty.Property.WorldCenterOfMass);

            LogAssert.Expect(LogType.Error, new Regex("read-only"));
            _command.OnEnter();
        }

        // These GUIDs are Fungus's own, which is what lets its saved commands load as ours
        [TestCase(typeof(RigidbodyProperty), "cdf9b24957fec22439bac2223dd88461")]
        [TestCase(typeof(Rigidbody2DProperty), "3e16d7fb8c3b00d4c969c48110fc69c2")]
        public void FungusCommand_KeepsItsScriptGuid(System.Type commandType, string fungusGuid)
        {
            var command = (MonoBehaviour)_go.AddComponent(commandType);
            string path = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(command));

            Assert.AreEqual(fungusGuid, AssetDatabase.AssetPathToGUID(path));
        }

        private void Use(IVariable variable)
        {
            GetField<VariableReference>("_inOutVar").Variable = variable;
        }

        private void Configure(BaseVariableProperty.GetSet getOrSet, RigidbodyProperty.Property property)
        {
            _command.getOrSet = getOrSet;
            SetField("_dimension", PhysicsBodyProperty.Dimension.ThreeD);
            SetField("_property", property);
        }

        private void Configure(BaseVariableProperty.GetSet getOrSet, Rigidbody2DProperty.Property property)
        {
            _command.getOrSet = getOrSet;
            SetField("_dimension", PhysicsBodyProperty.Dimension.TwoD);
            SetField("_property2D", property);
        }

        private T GetField<T>(string fieldName)
        {
            return (T)FindField(fieldName).GetValue(_command);
        }

        private void SetField(string fieldName, object value)
        {
            FindField(fieldName).SetValue(_command, value);
        }

        private static FieldInfo FindField(string fieldName)
        {
            return typeof(PhysicsBodyProperty).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        }
    }
}
