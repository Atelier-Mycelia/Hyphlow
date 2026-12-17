using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
	/// <summary>
	/// Get or Set a property of a Sprite component
	/// </summary>
	[PassesTorchTo(typeof(AtMycelia.Hyphlow.SpriteProperty))]
	[CommandInfo("Property",
				 "Sprite",
				 "Get or Set a property of a Sprite component")]
	[AddComponentMenu("")]
	[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
	public class SpriteProperty : BaseInOutProperty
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
		[FormerlySerializedAs("property")]
		protected Property _property;

		[SerializeField]
		protected SpriteData _spriteData = new SpriteData();

		[Tooltip("Variable to put the current value into")]
		[SerializeField]
		[ContentTypeConstraint(typeof(float), typeof(Vector2), typeof(Vector4), typeof(bool))]
		protected VariableReference _inOutRef = new VariableReference();

		// Used to be the target, as a legacy Variable component
		[SerializeField]
		[HideInInspector]
		[FormerlySerializedAs("spriteVar")]
		[FormerlySerializedAs("_spriteVar")]
		protected SpriteVariable _oldSpriteVar;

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

		public override void UpgradeLegacyData()
		{
			base.UpgradeLegacyData();
			CarryOldTarget(ref _oldSpriteVar);
		}

#if UNITY_EDITOR
		protected override void FillSuccessor(Hyphommand successor)
		{
			base.FillSuccessor(successor);
			var next = (AtMycelia.Hyphlow.SpriteProperty)successor;
			next._property = (AtMycelia.Hyphlow.SpriteProperty.Property)(int)_property;
			next._spriteData = _spriteData;
			next._inOutRef = _inOutRef;
		}
#endif
	}
}
