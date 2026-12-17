using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
	/// <summary>
	/// Get or Set a property of a Vector3 component
	/// </summary>
	[PassesTorchTo(typeof(AtMycelia.Hyphlow.Vector3Property))]
	[CommandInfo("Property",
				 "Vector3",
				 "Get or Set a property of a Vector3 component")]
	[AddComponentMenu("")]
	[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
	public class Vector3Property : BaseInOutProperty
	{
		// Serialized by value, in Fungus's order. Only append.
		public enum Property
		{
			X,
			Y,
			Z,
			Normalized,
			Magnitude,
			SqrMagnitude,
		}

		[SerializeField]
		[FormerlySerializedAs("property")]
		protected Property _property;

		[SerializeField]
		protected Vector3Data _vector3Data = new Vector3Data();

		[Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
		[SerializeField]
		[ContentTypeConstraint(typeof(float), typeof(Vector3))]
		protected VariableReference _inOutRef = new VariableReference();

		// Used to be the target, as a legacy Variable component
		[SerializeField]
		[HideInInspector]
		[FormerlySerializedAs("vector3Var")]
		protected Vector3Variable _oldVector3Var;

		protected override VariableReference InOutRef => _inOutRef;
		protected override VariableData TargetData => _vector3Data;
		protected override string TargetTypeName => nameof(Vector3);
		protected override string PropertyName => _property.ToString();

		protected override Type PropertyType => _property == Property.Normalized ?
			typeof(Vector3) :
			typeof(float);

		protected override bool IsReadOnly => _property > Property.Z;

		protected override object ReadProperty()
		{
			Vector3 target = _vector3Data.Value;
			switch (_property)
			{
				case Property.X: return target.x;
				case Property.Y: return target.y;
				case Property.Z: return target.z;
				case Property.Normalized: return target.normalized;
				case Property.Magnitude: return target.magnitude;
				case Property.SqrMagnitude: return target.sqrMagnitude;
				default: throw new System.ArgumentOutOfRangeException(nameof(_property));
			}
		}

		protected override void WriteProperty(object value)
		{
			Vector3 target = _vector3Data.Value;
			target[(int)_property] = (float)value;
			_vector3Data.Value = target;
		}

		public override void UpgradeLegacyData()
		{
			base.UpgradeLegacyData();
			CarryOldTarget(ref _oldVector3Var);
		}

#if UNITY_EDITOR
		protected override void FillSuccessor(Hyphommand successor)
		{
			base.FillSuccessor(successor);
			var next = (AtMycelia.Hyphlow.Vector3Property)successor;
			next._property = (AtMycelia.Hyphlow.Vector3Property.Property)(int)_property;
			next._vector3Data = _vector3Data;
			next._inOutRef = _inOutRef;
		}
#endif
	}
}
