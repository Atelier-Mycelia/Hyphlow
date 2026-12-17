using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
	/// <summary>
	/// Get or Set a property of a AudioClip component
	/// </summary>
	[Serializable]
	[CommandInfo("Property",
				 "AudioClip",
				 "Get or Set a property of a AudioClip component", priority: 1)]
	public class AudioClipProperty : InOutPropertyHyphommand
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
		protected internal Property _property;

		[SerializeField]
		protected internal AudioClipData _audioClipData = new AudioClipData();

		[Tooltip("Variable to put the current value into")]
		[SerializeField]
		[ContentTypeConstraint(typeof(float), typeof(int), typeof(bool))]
		protected internal VariableReference _inOutRef = new VariableReference();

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
	}
}
