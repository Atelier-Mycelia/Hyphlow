using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;

namespace AtMycelia.Hyphlow.Tests
{
	public class ColliderVariableTests
	{
		[SetUp]
		public void SetUp()
		{
			_go = new GameObject("ColliderVariableTests");
			_collider = _go.AddComponent<BoxCollider>();
			_other = _go.AddComponent<SphereCollider>();
		}

		private GameObject _go;
		private Collider _collider;
		private Collider _other;

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(_go);
		}

		// NotEquals used to give Equals' answer
		[Test]
		public void NotEquals_IsTheOppositeOfEquals()
		{
			var variable = new ColliderThreeDMuscariable { Value = _collider };

			Assert.IsTrue(variable.Evaluate(CompareOperator.Equals, _collider));
			Assert.IsFalse(variable.Evaluate(CompareOperator.NotEquals, _collider));
			Assert.IsFalse(variable.Evaluate(CompareOperator.Equals, _other));
			Assert.IsTrue(variable.Evaluate(CompareOperator.NotEquals, _other));
		}

		[Test]
		public void AnEmptyVariable_CanBeCompared()
		{
			var variable = new ColliderThreeDMuscariable();

			Assert.IsTrue(variable.Evaluate(CompareOperator.NotEquals, _collider));
		}
	}
}
