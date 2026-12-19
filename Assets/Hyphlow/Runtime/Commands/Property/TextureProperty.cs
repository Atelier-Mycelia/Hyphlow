using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
	/// <summary>
	/// Get or Set a property of a Texture component
	/// </summary>
	[Serializable]
	[CommandInfo("Property",
				 "Texture",
				 "Get or Set a property of a Texture component", priority: 1)]
	public class TextureProperty : InOutPropertyHyphommand
	{
		// Serialized by value, in Fungus's order. Only append.
		public enum Property
		{
			Width,
			Height,
			IsReadable,
			AnisoLevel,
			MipMapBias,
			TexelSize,
			MipmapCount,
		}

		[SerializeField]
		protected internal Property _property;

		[SerializeField]
		protected internal TextureData _textureData = new TextureData();

		[Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
		[SerializeField]
		[ContentTypeConstraint(typeof(int), typeof(bool), typeof(float), typeof(Vector2))]
		protected internal VariableReference _inOutRef = new VariableReference();

		protected override VariableReference InOutRef => _inOutRef;
		protected override VariableData TargetData => _textureData;
		protected override string TargetTypeName => nameof(Texture);
		protected override string PropertyName => _property.ToString();

		protected override Type PropertyType
		{
			get
			{
				switch (_property)
				{
					case Property.IsReadable: return typeof(bool);
					case Property.MipMapBias: return typeof(float);
					case Property.TexelSize: return typeof(Vector2);
					default: return typeof(int);
				}
			}
		}

		protected override bool IsReadOnly => _property == Property.IsReadable ||
			_property == Property.TexelSize ||
			_property == Property.MipmapCount;

		protected override object ReadProperty()
		{
			Texture target = _textureData.Value;
			switch (_property)
			{
				case Property.Width: return target.width;
				case Property.Height: return target.height;
				case Property.IsReadable: return target.isReadable;
				case Property.AnisoLevel: return target.anisoLevel;
				case Property.MipMapBias: return target.mipMapBias;
				case Property.TexelSize: return target.texelSize;
				case Property.MipmapCount: return target.mipmapCount;
				default: throw new System.ArgumentOutOfRangeException(nameof(_property));
			}
		}

		protected override void WriteProperty(object value)
		{
			Texture target = _textureData.Value;
			switch (_property)
			{
				case Property.Width: target.width = (int)value; break;
				case Property.Height: target.height = (int)value; break;
				case Property.AnisoLevel: target.anisoLevel = (int)value; break;
				case Property.MipMapBias: target.mipMapBias = (float)value; break;
			}
		}
	}
}
