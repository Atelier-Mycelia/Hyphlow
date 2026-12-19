using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
	/// <summary>
	/// Get or Set a property of a Sprite component
	/// </summary>
	[Serializable]
	[CommandInfo("Property",
				 "Sprite",
				 "Get or Set a property of a Sprite component", priority: 1)]
	public class SpriteProperty : InOutPropertyHyphommand
	{
		// Serialized by value, in Fungus's order. Only append.
		public enum Property
		{
			Border,
			PixelsPerUnit,
			Pivot,
			Packed,
			TextureRectOffset,
		}

		[SerializeField]
		protected internal Property _property;

		[SerializeField]
		protected internal SpriteData _spriteData = new SpriteData();

		[Tooltip("Variable to put the current value into")]
		[SerializeField]
		[ContentTypeConstraint(typeof(float), typeof(Vector2), typeof(Vector4), typeof(bool))]
		protected internal VariableReference _inOutRef = new VariableReference();

		protected override VariableReference InOutRef => _inOutRef;
		protected override VariableData TargetData => _spriteData;
		protected override string TargetTypeName => nameof(Sprite);
		protected override string PropertyName => _property.ToString();

		protected override Type PropertyType
		{
			get
			{
				switch (_property)
				{
					case Property.Border: return typeof(Vector4);
					case Property.PixelsPerUnit: return typeof(float);
					case Property.Packed: return typeof(bool);
					default: return typeof(Vector2);
				}
			}
		}

		// A Sprite's properties can only be set when it's created
		protected override bool IsReadOnly => true;

		protected override object ReadProperty()
		{
			Sprite target = _spriteData.Value;
			switch (_property)
			{
				case Property.Border: return target.border;
				case Property.PixelsPerUnit: return target.pixelsPerUnit;
				case Property.Pivot: return target.pivot;
				case Property.Packed: return target.packed;
				case Property.TextureRectOffset: return target.textureRectOffset;
				default: throw new System.ArgumentOutOfRangeException(nameof(_property));
			}
		}

		protected override void WriteProperty(object value)
		{
		}
	}
}
