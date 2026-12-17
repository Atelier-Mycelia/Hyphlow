using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
	/// <summary>
	/// Get or Set a property of a Vector2 component
	/// </summary>
	[Serializable]
	[CommandInfo("Property",
				 "Vector2",
				 "Get or Set a property of a Vector2 component", priority: 1)]
	public class Vector2Property : InOutPropertyHyphommand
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
		protected internal Property _property;

		[SerializeField]
		protected internal Vector2Data _vector2Data = new Vector2Data();

		[Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
		[SerializeField]
		[ContentTypeConstraint(typeof(float), typeof(Vector2))]
		protected internal VariableReference _inOutRef = new VariableReference();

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
	}
}
