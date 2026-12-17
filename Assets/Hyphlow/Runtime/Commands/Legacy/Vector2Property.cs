using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
	/// <summary>
	/// Get or Set a property of a Vector2 component
	/// </summary>
	[PassesTorchTo(typeof(AtMycelia.Hyphlow.Vector2Property))]
	[CommandInfo("Property",
				 "Vector2",
				 "Get or Set a property of a Vector2 component")]
	[AddComponentMenu("")]
	[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
	public class Vector2Property : BaseInOutProperty
	{
		// Serialized by value, in Fungus's order. Only append.
		public enum Property
		{
			X,
			Y,
			Normalized,
			Magnitude,
			SqrMagnitude,
		}

		[SerializeField]
		[FormerlySerializedAs("property")]
		protected Property _property;

		[SerializeField]
		protected Vector2Data _vector2Data = new Vector2Data();

		[Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
		[SerializeField]
		[ContentTypeConstraint(typeof(float), typeof(Vector2))]
		protected VariableReference _inOutRef = new VariableReference();

		// Used to be the target, as a legacy Variable component
		[SerializeField]
		[HideInInspector]
		[FormerlySerializedAs("vector2Var")]
		protected Vector2Variable _oldVector2Var;

		protected override VariableReference InOutRef => _inOutRef;
		protected override VariableData TargetData => _vector2Data;
		protected override string TargetTypeName => nameof(Vector2);
		protected override string PropertyName => _property.ToString();

		protected override Type PropertyType => _property == Property.Normalized ?
			typeof(Vector2) :
			typeof(float);

		protected override bool IsReadOnly => _property > Property.Y;

		protected override object ReadProperty()
		{
			Vector2 target = _vector2Data.Value;
			switch (_property)
			{
				case Property.X: return target.x;
				case Property.Y: return target.y;
				case Property.Normalized: return target.normalized;
				case Property.Magnitude: return target.magnitude;
				case Property.SqrMagnitude: return target.sqrMagnitude;
				default: throw new System.ArgumentOutOfRangeException(nameof(_property));
			}
		}

		protected override void WriteProperty(object value)
		{
			Vector2 target = _vector2Data.Value;
			target[(int)_property] = (float)value;
			_vector2Data.Value = target;
		}

		public override void UpgradeLegacyData()
		{
			base.UpgradeLegacyData();
			CarryOldTarget(ref _oldVector2Var);
		}

#if UNITY_EDITOR
		protected override void FillSuccessor(Hyphommand successor)
		{
			base.FillSuccessor(successor);
			var next = (AtMycelia.Hyphlow.Vector2Property)successor;
			next._property = (AtMycelia.Hyphlow.Vector2Property.Property)(int)_property;
			next._vector2Data = _vector2Data;
			next._inOutRef = _inOutRef;
		}
#endif
	}
}
