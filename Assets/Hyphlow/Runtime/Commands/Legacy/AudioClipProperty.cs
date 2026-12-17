using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
	/// <summary>
	/// Get or Set a property of a AudioClip component
	/// </summary>
	[PassesTorchTo(typeof(AtMycelia.Hyphlow.AudioClipProperty))]
	[CommandInfo("Property",
				 "AudioClip",
				 "Get or Set a property of a AudioClip component")]
	[AddComponentMenu("")]
	[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
	public class AudioClipProperty : BaseInOutProperty
	{
		// Serialized by value, in Fungus's order. Only append.
		public enum Property
		{
			Length,
			Samples,
			Channels,
			Frequency,
			PreloadAudioData,
			Ambisonic,
			LoadInBackground,
		}

		[SerializeField]
		[FormerlySerializedAs("property")]
		protected Property _property;

		[SerializeField]
		[FormerlySerializedAs("audioClipData")]
		protected AudioClipData _audioClipData = new AudioClipData();

		[Tooltip("Variable to put the current value into")]
		[SerializeField]
		[ContentTypeConstraint(typeof(float), typeof(int), typeof(bool))]
		protected VariableReference _inOutRef = new VariableReference();

		protected override VariableReference InOutRef => _inOutRef;
		protected override VariableData TargetData => _audioClipData;
		protected override string TargetTypeName => nameof(AudioClip);
		protected override string PropertyName => _property.ToString();

		protected override Type PropertyType
		{
			get
			{
				switch (_property)
				{
					case Property.Length: return typeof(float);
					case Property.Samples:
					case Property.Channels:
					case Property.Frequency:
						return typeof(int);
					default: return typeof(bool);
				}
			}
		}

		// These are all import settings, or follow from the audio itself
		protected override bool IsReadOnly => true;

		protected override object ReadProperty()
		{
			AudioClip target = _audioClipData.Value;
			switch (_property)
			{
				case Property.Length: return target.length;
				case Property.Samples: return target.samples;
				case Property.Channels: return target.channels;
				case Property.Frequency: return target.frequency;
				case Property.PreloadAudioData: return target.preloadAudioData;
				case Property.Ambisonic: return target.ambisonic;
				case Property.LoadInBackground: return target.loadInBackground;
				default: throw new System.ArgumentOutOfRangeException(nameof(_property));
			}
		}

		protected override void WriteProperty(object value)
		{
		}

#if UNITY_EDITOR
		protected override void FillSuccessor(Hyphommand successor)
		{
			base.FillSuccessor(successor);
			var next = (AtMycelia.Hyphlow.AudioClipProperty)successor;
			next._property = (AtMycelia.Hyphlow.AudioClipProperty.Property)(int)_property;
			next._audioClipData = _audioClipData;
			next._inOutRef = _inOutRef;
		}
#endif
	}
}
