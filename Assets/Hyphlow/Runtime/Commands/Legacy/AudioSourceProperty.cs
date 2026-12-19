using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Scripting.APIUpdating;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
	/// <summary>
	/// Get or Set a property of a AudioSource component
	/// </summary>
	[PassesTorchTo(typeof(AtMycelia.Hyphlow.AudioSourceProperty))]
	[CommandInfo("Property",
				 "AudioSource",
				 "Get or Set a property of a AudioSource component")]
	[AddComponentMenu("")]
	[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
	public class AudioSourceProperty : BaseInOutProperty
	{
		// Serialized by value, in Fungus's order. Only append. Clip and OutputAudioMixerGroup
		// used to sit after TimeSamples, which made Fungus projects load the wrong properties.
		public enum Property
		{
			Volume,
			Pitch,
			Time,
			TimeSamples,
			IsPlaying,
			IsVirtual,
			Loop,
			IgnoreListenerVolume,
			PlayOnAwake,
			IgnoreListenerPause,
			PanStereo,
			SpatialBlend,
			Spatialize,
			SpatializePostEffects,
			ReverbZoneMix,
			BypassEffects,
			BypassListenerEffects,
			BypassReverbZones,
			DopplerLevel,
			Spread,
			Priority,
			Mute,
			MinDistance,
			MaxDistance,
			Clip,
			OutputAudioMixerGroup,
		}

		[SerializeField]
		[FormerlySerializedAs("property")]
		protected Property _property;

		[SerializeField]
		[FormerlySerializedAs("audioSourceData")]
		protected AudioSourceData _audioSourceData = new AudioSourceData();

		[Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
		[SerializeField]
		[ContentTypeConstraint(typeof(float), typeof(int), typeof(AudioClip), typeof(bool),
			typeof(AudioMixerGroup))]
		protected VariableReference _inOutRef = new VariableReference();

		// Fungus's target, as a legacy Variable component
		[SerializeField]
		[HideInInspector]
		[FormerlySerializedAs("audioSourceVar")]
		protected AudioSourceVariable _oldAudioSourceVar;

		protected override VariableReference InOutRef => _inOutRef;
		protected override VariableData TargetData => _audioSourceData;
		protected override string TargetTypeName => nameof(AudioSource);
		protected override string PropertyName => _property.ToString();

		protected override Type PropertyType
		{
			get
			{
				switch (_property)
				{
					case Property.Volume:
					case Property.Pitch:
					case Property.Time:
					case Property.PanStereo:
					case Property.SpatialBlend:
					case Property.ReverbZoneMix:
					case Property.DopplerLevel:
					case Property.Spread:
					case Property.MinDistance:
					case Property.MaxDistance:
						return typeof(float);
					case Property.TimeSamples:
					case Property.Priority:
						return typeof(int);
					case Property.Clip: return typeof(AudioClip);
					case Property.OutputAudioMixerGroup: return typeof(AudioMixerGroup);
					default: return typeof(bool);
				}
			}
		}

		protected override bool IsReadOnly => _property == Property.IsPlaying ||
			_property == Property.IsVirtual;

		protected override object ReadProperty()
		{
			AudioSource target = _audioSourceData.Value;
			switch (_property)
			{
				case Property.Volume: return target.volume;
				case Property.Pitch: return target.pitch;
				case Property.Time: return target.time;
				case Property.TimeSamples: return target.timeSamples;
				case Property.Clip: return target.clip;
				case Property.OutputAudioMixerGroup: return target.outputAudioMixerGroup;
				case Property.IsPlaying: return target.isPlaying;
				case Property.IsVirtual: return target.isVirtual;
				case Property.Loop: return target.loop;
				case Property.IgnoreListenerVolume: return target.ignoreListenerVolume;
				case Property.PlayOnAwake: return target.playOnAwake;
				case Property.IgnoreListenerPause: return target.ignoreListenerPause;
				case Property.PanStereo: return target.panStereo;
				case Property.SpatialBlend: return target.spatialBlend;
				case Property.Spatialize: return target.spatialize;
				case Property.SpatializePostEffects: return target.spatializePostEffects;
				case Property.ReverbZoneMix: return target.reverbZoneMix;
				case Property.BypassEffects: return target.bypassEffects;
				case Property.BypassListenerEffects: return target.bypassListenerEffects;
				case Property.BypassReverbZones: return target.bypassReverbZones;
				case Property.DopplerLevel: return target.dopplerLevel;
				case Property.Spread: return target.spread;
				case Property.Priority: return target.priority;
				case Property.Mute: return target.mute;
				case Property.MinDistance: return target.minDistance;
				case Property.MaxDistance: return target.maxDistance;
				default: throw new System.ArgumentOutOfRangeException(nameof(_property));
			}
		}

		protected override void WriteProperty(object value)
		{
			AudioSource target = _audioSourceData.Value;
			switch (_property)
			{
				case Property.Volume: target.volume = (float)value; break;
				case Property.Pitch: target.pitch = (float)value; break;
				case Property.Time: target.time = (float)value; break;
				case Property.TimeSamples: target.timeSamples = (int)value; break;
				case Property.Clip: target.clip = (AudioClip)value; break;
				case Property.OutputAudioMixerGroup: target.outputAudioMixerGroup = (AudioMixerGroup)value; break;
				case Property.Loop: target.loop = (bool)value; break;
				case Property.IgnoreListenerVolume: target.ignoreListenerVolume = (bool)value; break;
				case Property.PlayOnAwake: target.playOnAwake = (bool)value; break;
				case Property.IgnoreListenerPause: target.ignoreListenerPause = (bool)value; break;
				case Property.PanStereo: target.panStereo = (float)value; break;
				case Property.SpatialBlend: target.spatialBlend = (float)value; break;
				case Property.Spatialize: target.spatialize = (bool)value; break;
				case Property.SpatializePostEffects: target.spatializePostEffects = (bool)value; break;
				case Property.ReverbZoneMix: target.reverbZoneMix = (float)value; break;
				case Property.BypassEffects: target.bypassEffects = (bool)value; break;
				case Property.BypassListenerEffects: target.bypassListenerEffects = (bool)value; break;
				case Property.BypassReverbZones: target.bypassReverbZones = (bool)value; break;
				case Property.DopplerLevel: target.dopplerLevel = (float)value; break;
				case Property.Spread: target.spread = (float)value; break;
				case Property.Priority: target.priority = (int)value; break;
				case Property.Mute: target.mute = (bool)value; break;
				case Property.MinDistance: target.minDistance = (float)value; break;
				case Property.MaxDistance: target.maxDistance = (float)value; break;
			}
		}

		public override void UpgradeLegacyData()
		{
			base.UpgradeLegacyData();
			CarryOldTarget(ref _oldAudioSourceVar);
		}

#if UNITY_EDITOR
		protected override void FillSuccessor(Hyphommand successor)
		{
			base.FillSuccessor(successor);
			var next = (AtMycelia.Hyphlow.AudioSourceProperty)successor;
			next._property = (AtMycelia.Hyphlow.AudioSourceProperty.Property)(int)_property;
			next._audioSourceData = _audioSourceData;
			next._inOutRef = _inOutRef;
		}
#endif
	}
}
