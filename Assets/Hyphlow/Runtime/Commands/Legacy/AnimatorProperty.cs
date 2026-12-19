using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
	/// <summary>
	/// Get or Set a property of a Animator component
	/// </summary>
	[PassesTorchTo(typeof(AtMycelia.Hyphlow.AnimatorProperty))]
	[CommandInfo("Property",
				 "Animator",
				 "Get or Set a property of a Animator component")]
	[AddComponentMenu("")]
	[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
	public class AnimatorProperty : BaseInOutProperty
	{
		// Serialized by value, and the order up to KeepAnimatorControllerStateOnDisable matches
		// Fungus's. Only append.
		public enum Property
		{
			IsOptimizable,
			IsHuman,
			HasRootMotion,
			HumanScale,
			IsInitialized,
			DeltaPosition,
			DeltaRotation,
			Velocity,
			AngularVelocity,
			RootPosition,
			RootRotation,
			ApplyRootMotion,
			HasTransformHierarchy,
			GravityWeight,
			BodyPosition,
			BodyRotation,
			StabilizeFeet,
			LayerCount,
			ParameterCount,
			FeetPivotActive,
			PivotWeight,
			PivotPosition,
			IsMatchingTarget,
			Speed,
			TargetPosition,
			TargetRotation,
			PlaybackTime,
			RecorderStartTime,
			RecorderStopTime,
			HasBoundPlayables,
			LayersAffectMassCenter,
			LeftFeetBottomHeight,
			RightFeetBottomHeight,
			LogWarnings,
			FireEvents,
			// What Unity called KeepAnimatorStateOnDisable before 2022.2
			KeepAnimatorControllerStateOnDisable,
			KeepAnimatorStateOnDisable,
			WriteDefaultValuesOnDisable,
		}

		[SerializeField]
		[FormerlySerializedAs("property")]
		protected Property _property;

		[SerializeField]
		protected AnimatorData _animatorData = new AnimatorData();

		// Kept the name it had before BaseInOutProperty, so that scenes saved since then still
		// load it
		[Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
		[SerializeField]
		[ContentTypeConstraint(typeof(bool), typeof(float), typeof(int), typeof(Vector3),
			typeof(Vector4), typeof(Quaternion))]
		protected VariableReference _inOutVar = new VariableReference();

		// Used to be the target, as a legacy Variable component
		[SerializeField]
		[HideInInspector]
		[FormerlySerializedAs("animatorVar")]
		protected AnimatorVariable _oldAnimatorVar;

		// Used to be the target, before it could be given directly
		[SerializeField]
		[HideInInspector]
		[FormerlySerializedAs("_animatorVar")]
		protected VariableReference _oldAnimatorRef = new VariableReference();

		protected override VariableReference InOutRef => _inOutVar;
		protected override VariableData TargetData => _animatorData;
		protected override string TargetTypeName => nameof(Animator);
		protected override string PropertyName => _property.ToString();

		protected override Type PropertyType
		{
			get
			{
				switch (_property)
				{
					case Property.HumanScale:
					case Property.GravityWeight:
					case Property.FeetPivotActive:
					case Property.PivotWeight:
					case Property.Speed:
					case Property.PlaybackTime:
					case Property.RecorderStartTime:
					case Property.RecorderStopTime:
					case Property.LeftFeetBottomHeight:
					case Property.RightFeetBottomHeight:
						return typeof(float);
					case Property.DeltaPosition:
					case Property.Velocity:
					case Property.AngularVelocity:
					case Property.RootPosition:
					case Property.BodyPosition:
					case Property.PivotPosition:
					case Property.TargetPosition:
						return typeof(Vector3);
					case Property.DeltaRotation:
					case Property.RootRotation:
					case Property.BodyRotation:
					case Property.TargetRotation:
						return typeof(Quaternion);
					case Property.LayerCount:
					case Property.ParameterCount:
						return typeof(int);
					default:
						return typeof(bool);
				}
			}
		}

		protected override bool IsReadOnly
		{
			get
			{
				switch (_property)
				{
					case Property.RootPosition:
					case Property.RootRotation:
					case Property.ApplyRootMotion:
					case Property.BodyPosition:
					case Property.BodyRotation:
					case Property.StabilizeFeet:
					case Property.FeetPivotActive:
					case Property.Speed:
					case Property.PlaybackTime:
					case Property.RecorderStartTime:
					case Property.RecorderStopTime:
					case Property.LayersAffectMassCenter:
					case Property.LogWarnings:
					case Property.FireEvents:
					case Property.KeepAnimatorControllerStateOnDisable:
					case Property.KeepAnimatorStateOnDisable:
					case Property.WriteDefaultValuesOnDisable:
						return false;
					default:
						return true;
				}
			}
		}

		protected override object ReadProperty()
		{
			Animator target = _animatorData.Value;
			switch (_property)
			{
				case Property.IsOptimizable: return target.isOptimizable;
				case Property.IsHuman: return target.isHuman;
				case Property.HasRootMotion: return target.hasRootMotion;
				case Property.HumanScale: return target.humanScale;
				case Property.IsInitialized: return target.isInitialized;
				case Property.DeltaPosition: return target.deltaPosition;
				case Property.DeltaRotation: return target.deltaRotation;
				case Property.Velocity: return target.velocity;
				case Property.AngularVelocity: return target.angularVelocity;
				case Property.RootPosition: return target.rootPosition;
				case Property.RootRotation: return target.rootRotation;
				case Property.ApplyRootMotion: return target.applyRootMotion;
				case Property.HasTransformHierarchy: return target.hasTransformHierarchy;
				case Property.GravityWeight: return target.gravityWeight;
				case Property.BodyPosition: return target.bodyPosition;
				case Property.BodyRotation: return target.bodyRotation;
				case Property.StabilizeFeet: return target.stabilizeFeet;
				case Property.LayerCount: return target.layerCount;
				case Property.ParameterCount: return target.parameterCount;
				case Property.FeetPivotActive: return target.feetPivotActive;
				case Property.PivotWeight: return target.pivotWeight;
				case Property.PivotPosition: return target.pivotPosition;
				case Property.IsMatchingTarget: return target.isMatchingTarget;
				case Property.Speed: return target.speed;
				case Property.TargetPosition: return target.targetPosition;
				case Property.TargetRotation: return target.targetRotation;
				case Property.PlaybackTime: return target.playbackTime;
				case Property.RecorderStartTime: return target.recorderStartTime;
				case Property.RecorderStopTime: return target.recorderStopTime;
				case Property.HasBoundPlayables: return target.hasBoundPlayables;
				case Property.LayersAffectMassCenter: return target.layersAffectMassCenter;
				case Property.LeftFeetBottomHeight: return target.leftFeetBottomHeight;
				case Property.RightFeetBottomHeight: return target.rightFeetBottomHeight;
				case Property.LogWarnings: return target.logWarnings;
				case Property.FireEvents: return target.fireEvents;
				case Property.KeepAnimatorControllerStateOnDisable:
				case Property.KeepAnimatorStateOnDisable:
					return target.keepAnimatorStateOnDisable;
				case Property.WriteDefaultValuesOnDisable: return target.writeDefaultValuesOnDisable;
				default: throw new System.ArgumentOutOfRangeException(nameof(_property));
			}
		}

		protected override void WriteProperty(object value)
		{
			Animator target = _animatorData.Value;
			switch (_property)
			{
				case Property.RootPosition: target.rootPosition = (Vector3)value; break;
				case Property.RootRotation: target.rootRotation = (Quaternion)value; break;
				case Property.ApplyRootMotion: target.applyRootMotion = (bool)value; break;
				case Property.BodyPosition: target.bodyPosition = (Vector3)value; break;
				case Property.BodyRotation: target.bodyRotation = (Quaternion)value; break;
				case Property.StabilizeFeet: target.stabilizeFeet = (bool)value; break;
				case Property.FeetPivotActive: target.feetPivotActive = (float)value; break;
				case Property.Speed: target.speed = (float)value; break;
				case Property.PlaybackTime: target.playbackTime = (float)value; break;
				case Property.RecorderStartTime: target.recorderStartTime = (float)value; break;
				case Property.RecorderStopTime: target.recorderStopTime = (float)value; break;
				case Property.LayersAffectMassCenter: target.layersAffectMassCenter = (bool)value; break;
				case Property.LogWarnings: target.logWarnings = (bool)value; break;
				case Property.FireEvents: target.fireEvents = (bool)value; break;
				case Property.KeepAnimatorControllerStateOnDisable:
				case Property.KeepAnimatorStateOnDisable:
					target.keepAnimatorStateOnDisable = (bool)value;
					break;
				case Property.WriteDefaultValuesOnDisable:
					target.writeDefaultValuesOnDisable = (bool)value;
					break;
			}
		}

		public override void UpgradeLegacyData()
		{
			base.UpgradeLegacyData();
			CarryOldTarget(ref _oldAnimatorVar);

			IVariable oldRefTarget = _oldAnimatorRef.Variable;
			if (oldRefTarget != null)
			{
				_animatorData.VarRef = oldRefTarget;
				_animatorData.VarOwner = _oldAnimatorRef.VarOwner;
				_oldAnimatorRef = new VariableReference();
			}
		}

#if UNITY_EDITOR
		protected override void FillSuccessor(Hyphommand successor)
		{
			base.FillSuccessor(successor);
			var next = (AtMycelia.Hyphlow.AnimatorProperty)successor;
			next._property = (AtMycelia.Hyphlow.AnimatorProperty.Property)(int)_property;
			next._animatorData = _animatorData;
			next._inOutRef = _inOutVar;
		}
#endif
	}
}
