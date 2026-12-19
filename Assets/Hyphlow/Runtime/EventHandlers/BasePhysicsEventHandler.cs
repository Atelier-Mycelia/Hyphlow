using UnityEngine.Serialization;
using AtMycelia.Events;
using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;
using UnityCollision = UnityEngine.Collision;

namespace AtMycelia.Hyphlow
{
	/// <summary>
	/// Base class for all of our physics event handlers
	/// </summary>
	[AddComponentMenu("")]
	[MovedFrom("AtMycelia.Mycorrhiza.EventHandlers")]
	public abstract class BasePhysicsEventHandler : EventHandler
	{
		[SerializeField] protected VarDataTagFilter _tagFilter = new VarDataTagFilter();

		[Tooltip("The GameObject to watch for trigger events. If left empty, the trigger events of the " +
			"GameObject this EventHandler is attached to will be watched.")]
		[SerializeField] protected GameObjectData _toWatch = new GameObjectData();

		[Flags]
		public enum PhysicsMessageType
		{
			Enter = 1 << 0,
			Stay = 1 << 1,
			Exit = 1 << 2,
		}

		[Tooltip("Which of the physics messages do we trigger on.")]
		[SerializeField]
		[EnumFlag]
[FormerlySerializedAs("FireOn")]
		protected PhysicsMessageType FireOn = PhysicsMessageType.Enter;

		protected override void Awake()
		{
			base.Awake();
			if (Application.IsPlaying(this))
			{
				AttachNotifierToRightObject();
			}
		}

		protected virtual void AttachNotifierToRightObject()
		{
			GameObject toAttachTo = this.gameObject;

			if (_toWatch != null && _toWatch.Value != null)
			{
				toAttachTo = _toWatch.Value;
			}

			_notifier = toAttachTo.GetOrAddComponent<PhysicsEventNotifier>();
		}

		protected PhysicsEventNotifier _notifier;

		protected bool PassesTagFilter(string tag)
		{
			return _tagFilter.PassesFilter(tag);
		}

		protected void ProcessTagFilterAndExecute(string tagOnOther)
		{
			if (_tagFilter.PassesFilter(tagOnOther))
			{
				ExecuteBlock();
			}
		}

		protected override void SetSubs(bool on)
		{
			base.SetSubs(on);
			if (_notifier == null)
			{
				// Expected to trigger when OnDisable gets called before Awake
				return;
			}
			if (on)
			{
				_notifier.TriggerEnter += OnTriggerEnterResponse;
				_notifier.TriggerStay += OnTriggerStayResponse;
				_notifier.TriggerExit += OnTriggerExitResponse;

				_notifier.TriggerEnter2D += OnTriggerEnterTwoDResponse;
				_notifier.TriggerStay2D += OnTriggerStayTwoDResponse;
				_notifier.TriggerExit2D += OnTriggerExitTwoDResponse;

				_notifier.CollisionEnter += OnCollisionEnterResponse;
				_notifier.CollisionStay += OnCollisionStayResponse;
				_notifier.CollisionExit += OnCollisionExitResponse;

				_notifier.CollisionEnter2D += OnCollisionEnterTwoDResponse;
				_notifier.CollisionStay2D += OnCollisionStayTwoDResponse;
				_notifier.CollisionExit2D += OnCollisionExitTwoDResponse;
			}
			else
			{
				_notifier.TriggerEnter -= OnTriggerEnterResponse;
				_notifier.TriggerStay -= OnTriggerStayResponse;
				_notifier.TriggerExit -= OnTriggerExitResponse;

				_notifier.TriggerEnter2D -= OnTriggerEnterTwoDResponse;
				_notifier.TriggerStay2D -= OnTriggerStayTwoDResponse;
				_notifier.TriggerExit2D -= OnTriggerExitTwoDResponse;

				_notifier.CollisionEnter -= OnCollisionEnterResponse;
				_notifier.CollisionStay -= OnCollisionStayResponse;
				_notifier.CollisionExit -= OnCollisionExitResponse;

				_notifier.CollisionEnter2D -= OnCollisionEnterTwoDResponse;
				_notifier.CollisionStay2D -= OnCollisionStayTwoDResponse;
				_notifier.CollisionExit2D -= OnCollisionExitTwoDResponse;
			}
		}

		// Callbacks for subclasses to override
		#region ThreeD
		protected virtual void OnTriggerEnterResponse(Collider col)
		{

		}

		protected virtual void OnTriggerStayResponse(Collider col)
		{

		}

		protected virtual void OnTriggerExitResponse(Collider col)
		{
			
		}

		protected virtual void OnCollisionEnterResponse(UnityCollision col)
		{
		}

		protected virtual void OnCollisionStayResponse(UnityCollision col)
		{
		}

		protected virtual void OnCollisionExitResponse(UnityCollision col)
		{
		}
		#endregion

		#region TwoD
		protected virtual void OnTriggerExitTwoDResponse(Collider2D col)
		{
		}

		protected virtual void OnTriggerStayTwoDResponse(Collider2D col)
		{
			
		}

		protected virtual void OnTriggerEnterTwoDResponse(Collider2D col)
		{
			
		}

		protected virtual void OnCollisionEnterTwoDResponse(Collision2D col)
		{
		}

		protected virtual void OnCollisionStayTwoDResponse(Collision2D col)
		{
		}

		protected virtual void OnCollisionExitTwoDResponse(Collision2D col)
		{
		}
		#endregion

		protected override void OnValidate()
		{
			base.OnValidate();

			if (_toWatch != null && !_toWatch.RepresentingVar && _toWatch.Value == null)
			{
				_toWatch.Value = this.gameObject;
			}
		}

		// Handle backward compatibility if needed
		protected override void OnAfterDeserializeBackwardsCompat()
		{
			base.OnAfterDeserializeBackwardsCompat();
			UpgradeLegacyData();
		}

		public override void UpgradeLegacyData()
		{
			base.UpgradeLegacyData();
			if (tagFilter != null && tagFilter.Length > 0)
			{
				_tagFilter = new VarDataTagFilter(tagFilter);
				tagFilter = null;
			}

			_toWatch.CarryLegacyData();
		}

#if UNITY_EDITOR
		protected override void FillSuccessor(Hyphandler successor)
		{
			base.FillSuccessor(successor);
			var next = (PhysicsHyphandler)successor;
			// The values of the two message type enums match
			next._fireOn = (PhysicsHyphandler.PhysicsMessageType)(int)FireOn;
			next._tagFilter = _tagFilter;
			if (!WatchesOwnObject())
			{
				next._toWatch = AnyVariableData.Holding(_toWatch);
			}
		}

		// The legacy handlers put their own object in an empty target, which is no different
		// from the successors' default of the Flowchart's object
		private bool WatchesOwnObject()
		{
			bool usesVariable = _toWatch.VarOwner != null || _toWatch.HasWaitingLegacyLink;
			if (usesVariable)
			{
				return false;
			}

			GameObject watched = _toWatch.Value;
			return watched == null || watched == gameObject;
		}
#endif

		[SerializeField]
		[HideInInspector]
[FormerlySerializedAs("tagFilter")]
		protected string[] tagFilter;
	}
}