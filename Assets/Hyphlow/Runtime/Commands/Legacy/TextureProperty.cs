using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
	/// <summary>
	/// Get or Set a property of a Texture component
	/// </summary>
	[PassesTorchTo(typeof(AtMycelia.Hyphlow.TextureProperty))]
	[CommandInfo("Property",
				 "Texture",
				 "Get or Set a property of a Texture component")]
	[AddComponentMenu("")]
	[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
	public class TextureProperty : BaseInOutProperty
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
		[FormerlySerializedAs("property")]
		protected Property _property;

		[SerializeField]
		protected TextureData _textureData = new TextureData();

		[Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
		[SerializeField]
		[ContentTypeConstraint(typeof(int), typeof(bool), typeof(float), typeof(Vector2))]
		protected VariableReference _inOutRef = new VariableReference();

		// Used to be the target, as a legacy Variable component
		[SerializeField]
		[HideInInspector]
		[FormerlySerializedAs("textureVar")]
		[FormerlySerializedAs("_textureVar")]
		protected TextureVariable _oldTextureVar;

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

		public override void UpgradeLegacyData()
		{
			base.UpgradeLegacyData();
			CarryOldTarget(ref _oldTextureVar);
		}

#if UNITY_EDITOR
		protected override void FillSuccessor(Hyphommand successor)
		{
			base.FillSuccessor(successor);
			var next = (AtMycelia.Hyphlow.TextureProperty)successor;
			next._property = (AtMycelia.Hyphlow.TextureProperty.Property)(int)_property;
			next._textureData = _textureData;
			next._inOutRef = _inOutRef;
		}
#endif
	}
}
