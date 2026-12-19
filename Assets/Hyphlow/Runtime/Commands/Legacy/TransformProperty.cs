using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.Serialization;
using Type = System.Type;

namespace AtMycelia.Hyphlow.Legacy
{
	/// <summary>
	/// Get or Set a property of a Transform component
	/// </summary>
	[PassesTorchTo(typeof(AtMycelia.Hyphlow.TransformProperty))]
	[CommandInfo("Property",
				 "Transform",
				 "Get or Set a property of a Transform component")]
	[AddComponentMenu("")]
	[MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
	public class TransformProperty : BaseInOutProperty
	{
		// Serialized by value, in Fungus's order. Only append.
		public enum Property
		{
			ChildCount,
			EulerAngles,
			Forward,
			HasChanged,
			HierarchyCapacity,
			HierarchyCount,
			LocalEulerAngles,
			LocalPosition,
			LocalScale,
			LossyScale,
			Parent,
			Position,
			Right,
			Root,
			Up,
			Rotation,
			LocalRotation,
			WorldToLocalMatrix,
			LocalToWorldMatrix,
		}

		[SerializeField]
		[FormerlySerializedAs("property")]
		protected Property _property = Property.Position;

		[SerializeField]
		[FormerlySerializedAs("transformData")]
		protected TransformData _transformData = new TransformData();

		// Unlike the other commands' _inOutRef, this kept the name it had before
		// BaseInOutProperty, so that scenes saved since then still load it.
		[Tooltip("Variable to read the new value from (Set), or to put the current value into (Get)")]
		[SerializeField]
		[ContentTypeConstraint(typeof(Vector3), typeof(Vector4), typeof(Quaternion), typeof(Transform),
			typeof(Matrix4x4), typeof(int), typeof(bool))]
		protected VariableReference _inOutVar = new VariableReference();

		// Where this kept the legacy in/out Variable until BaseInOutProperty. The base class's
		// field can't take this name over: saved data that has _inOutVar too would load
		// nothing into it.
		[SerializeField]
		[HideInInspector]
		[FormerlySerializedAs("inOutVarOld")]
		[FormerlySerializedAs("_inOutVarOld")]
		protected Variable _oldInOutVarOfTransform;

		protected override VariableReference InOutRef => _inOutVar;
		protected override VariableData TargetData => _transformData;
		protected override string TargetTypeName => nameof(Transform);
		protected override string PropertyName => _property.ToString();

		protected override Type PropertyType
		{
			get
			{
				switch (_property)
				{
					case Property.ChildCount:
					case Property.HierarchyCapacity:
					case Property.HierarchyCount:
						return typeof(int);
					case Property.HasChanged:
						return typeof(bool);
					case Property.Parent:
					case Property.Root:
						return typeof(Transform);
					case Property.Rotation:
					case Property.LocalRotation:
						return typeof(Quaternion);
					case Property.WorldToLocalMatrix:
					case Property.LocalToWorldMatrix:
						return typeof(Matrix4x4);
					default:
						return typeof(Vector3);
				}
			}
		}

		protected override bool IsReadOnly
		{
			get
			{
				switch (_property)
				{
					case Property.ChildCount:
					case Property.HierarchyCount:
					case Property.LossyScale:
					case Property.Root:
					case Property.WorldToLocalMatrix:
					case Property.LocalToWorldMatrix:
						return true;
					default:
						return false;
				}
			}
		}

		protected override object ReadProperty()
		{
			Transform target = _transformData.Value;
			switch (_property)
			{
				case Property.ChildCount: return target.childCount;
				case Property.EulerAngles: return target.eulerAngles;
				case Property.Forward: return target.forward;
				case Property.HasChanged: return target.hasChanged;
				case Property.HierarchyCapacity: return target.hierarchyCapacity;
				case Property.HierarchyCount: return target.hierarchyCount;
				case Property.LocalEulerAngles: return target.localEulerAngles;
				case Property.LocalPosition: return target.localPosition;
				case Property.LocalScale: return target.localScale;
				case Property.LossyScale: return target.lossyScale;
				case Property.Parent: return target.parent;
				case Property.Position: return target.position;
				case Property.Right: return target.right;
				case Property.Root: return target.root;
				case Property.Up: return target.up;
				case Property.Rotation: return target.rotation;
				case Property.LocalRotation: return target.localRotation;
				case Property.WorldToLocalMatrix: return target.worldToLocalMatrix;
				case Property.LocalToWorldMatrix: return target.localToWorldMatrix;
				default: throw new System.ArgumentOutOfRangeException(nameof(_property));
			}
		}

		protected override void WriteProperty(object value)
		{
			Transform target = _transformData.Value;
			switch (_property)
			{
				case Property.EulerAngles: target.eulerAngles = (Vector3)value; break;
				case Property.Forward: target.forward = (Vector3)value; break;
				case Property.HasChanged: target.hasChanged = (bool)value; break;
				case Property.HierarchyCapacity: target.hierarchyCapacity = (int)value; break;
				case Property.LocalEulerAngles: target.localEulerAngles = (Vector3)value; break;
				case Property.LocalPosition: target.localPosition = (Vector3)value; break;
				case Property.LocalScale: target.localScale = (Vector3)value; break;
				case Property.Parent: target.parent = (Transform)value; break;
				case Property.Position: target.position = (Vector3)value; break;
				case Property.Right: target.right = (Vector3)value; break;
				case Property.Up: target.up = (Vector3)value; break;
				case Property.Rotation: target.rotation = (Quaternion)value; break;
				case Property.LocalRotation: target.localRotation = (Quaternion)value; break;
			}
		}

		public override void UpgradeLegacyData()
		{
			if (_oldInOutVarOfTransform != null)
			{
				_oldInOutVar = _oldInOutVarOfTransform;
				_oldInOutVarOfTransform = null;
			}

			base.UpgradeLegacyData();
		}

#if UNITY_EDITOR
		protected override void FillSuccessor(Hyphommand successor)
		{
			base.FillSuccessor(successor);
			var next = (AtMycelia.Hyphlow.TransformProperty)successor;
			next._property = (AtMycelia.Hyphlow.TransformProperty.Property)(int)_property;
			next._transformData = _transformData;
			next._inOutVar = _inOutVar;
		}
#endif
	}
}
