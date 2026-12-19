using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
	/// <summary>
	/// Get or Set a property of a Vector4 component
	/// </summary>
	[PassesTorchTo(typeof(AtMycelia.Hyphlow.Vector4Property))]
	[CommandInfo("Property",
				 "Vector4",
				 "Get or Set a property of a Vector4 component")]
	[AddComponentMenu("")]
	[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
	public class Vector4Property : BaseInOutProperty
	{
		// Serialized by value. Only append.
		public enum Property
		{
			X,
			Y,
			Z,
			W,
			Magnitude,
			SqrMagnitude,
			Normalized,
		}

		[SerializeField]
		[FormerlySerializedAs("property")]
		protected Property _property;

		[SerializeField]
		[FormerlySerializedAs("vector4Data")]
		protected Vector4Data _vector4Data = new Vector4Data();

		[Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
		[SerializeField]
		[ContentTypeConstraint(typeof(float), typeof(Vector4))]
		protected VariableReference _inOutRef = new VariableReference();

		protected override VariableReference InOutRef => _inOutRef;
		protected override VariableData TargetData => _vector4Data;
		protected override string TargetTypeName => nameof(Vector4);
		protected override string PropertyName => _property.ToString();

		protected override Type PropertyType => _property == Property.Normalized ?
			typeof(Vector4) :
			typeof(float);

		protected override bool IsReadOnly => _property > Property.W;

		protected override object ReadProperty()
		{
			Vector4 target = _vector4Data.Value;
			switch (_property)
			{
				case Property.X: return target.x;
				case Property.Y: return target.y;
				case Property.Z: return target.z;
				case Property.W: return target.w;
				case Property.Magnitude: return target.magnitude;
				case Property.SqrMagnitude: return target.sqrMagnitude;
				case Property.Normalized: return target.normalized;
				default: throw new System.ArgumentOutOfRangeException(nameof(_property));
			}
		}

		protected override void WriteProperty(object value)
		{
			Vector4 target = _vector4Data.Value;
			target[(int)_property] = (float)value;
			_vector4Data.Value = target;
		}

#if UNITY_EDITOR
		protected override void FillSuccessor(Hyphommand successor)
		{
			base.FillSuccessor(successor);
			var next = (AtMycelia.Hyphlow.Vector4Property)successor;
			next._property = (AtMycelia.Hyphlow.Vector4Property.Property)(int)_property;
			next._vector4Data = _vector4Data;
			next._inOutRef = _inOutRef;
		}
#endif
	}
}
