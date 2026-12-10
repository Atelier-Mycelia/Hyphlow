using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;

namespace AtMycelia.Hyphlow.Tests
{
	public class QuaternionVariableTests
	{
		[SetUp]
		public void SetUp()
		{
			VariableTypeDiscovery.DiscoverAndRegister();
			_go = new GameObject("QuaternionVariableTests");
			_flowchart = _go.AddComponent<Flowchart>();
		}

		private GameObject _go;
		private Flowchart _flowchart;

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(_go);
		}

		[Test]
		public void NewVariableAndData_StartAtIdentity()
		{
			Assert.AreEqual(Quaternion.identity, new QuaternionMuscariable().Value);
			Assert.AreEqual(Quaternion.identity, new QuaternionData().Value);
		}

		[Test]
		public void QuaternionContentType_GetsItsOwnVariableType()
		{
			Assert.IsInstanceOf<QuaternionMuscariable>(
				VariableFactory.CreateByContentType(typeof(Quaternion)));
		}

		[Test]
		public void Variable_ReadsVectorsAsEulerAngles()
		{
			var rotation = new QuaternionMuscariable();

			rotation.Apply(SetOperator.Assign, (object)new Vector3(0f, 90f, 0f));
			AssertSameRotation(Quaternion.Euler(0f, 90f, 0f), rotation.Value);

			rotation.Apply(SetOperator.Multiply, (object)new Vector4(0f, 45f, 0f, 0f));
			AssertSameRotation(Quaternion.Euler(0f, 135f, 0f), rotation.Value);

			Assert.IsTrue(rotation.Evaluate(CompareOperator.Equals, (object)rotation.Value));
			Assert.IsTrue(rotation.Evaluate(CompareOperator.NotEquals, (object)new Vector3(0f, 10f, 0f)));
		}

		[Test]
		public void Data_ReadsAndWritesAVector3Variable()
		{
			IVariable angles = _flowchart.AddNewVariableOfContentType<Vector3>("angles",
				new Vector3(0f, 90f, 0f));
			var data = new QuaternionData();
			data.VarRef = angles;

			AssertSameRotation(Quaternion.Euler(0f, 90f, 0f), data.Value);
			AssertSameRotation(Quaternion.Euler(0f, 90f, 0f), (Quaternion)data.BoxedValue);

			data.Value = Quaternion.Euler(0f, 30f, 0f);
			Assert.AreEqual(30f, ((Vector3)angles.BoxedValue).y, 0.01f);

			data.BoxedValue = Quaternion.Euler(0f, 60f, 0f);
			Assert.AreEqual(60f, ((Vector3)angles.BoxedValue).y, 0.01f);
		}

		[Test]
		public void AnyData_KeepsAVectorVariableChosenForAQuaternionVariable()
		{
			IVariable angles = _flowchart.AddNewVariableOfContentType<Vector3>("angles", Vector3.up);
			var data = new AnyVariableData();
			data.SetFor(typeof(Vector3));
			data.VarRef = angles;

			data.SetFor(typeof(QuaternionMuscariable), typeof(Quaternion));

			Assert.AreSame(angles, data.VarRef);
		}

		private static void AssertSameRotation(Quaternion expected, Quaternion actual)
		{
			Assert.Less(Quaternion.Angle(expected, actual), 0.1f);
		}
	}
}
