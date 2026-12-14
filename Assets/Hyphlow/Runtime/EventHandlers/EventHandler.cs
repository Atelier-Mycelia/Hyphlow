using System.Reflection;
using UnityEngine;
using UnityEngine.Serialization;
namespace AtMycelia.Hyphlow
{
	public interface IEventHandler
	{
		IBlock ParentBlock { get; set; }
		string GetSummary();
		string DisplayNameAboveBlock { get; }

	}

	/// <summary>
	/// A Block may have an associated Event Handler which starts executing commands when
	/// a specific event occurs. 
	/// To create a custom Event Handler, simply subclass EventHandler and call the ExecuteBlock() method
	/// when the event occurs. 
	/// Add an EventHandlerInfo attibute and your new EventHandler class will automatically appear in the
	/// 'Execute On Event' dropdown menu when a block is selected.
	/// </summary>
	[RequireComponent(typeof(Block))]
	[RequireComponent(typeof(Flowchart))]
	[AddComponentMenu("")]
	[ExecuteInEditMode]
	public class EventHandler : MonoBehaviour, IEventHandler, ISerializationCallbackReceiver
	{
		[SerializeField, HideInInspector]
		[FormerlySerializedAs("parentSequence")]
		[FormerlySerializedAs("parentBlock")]
		[FormerlySerializedAs("_parentBlock")]
		protected Block _parentMbBlock;

		[SerializeField, HideInInspector] protected BlockReference _parentBlockReference = new BlockReference();
		// ^ For when we migrate Blocks to be POCOs instead of MonoBehaviours. This will allow us more
		// flexibility in how we store the parent block reference.
		[Tooltip("If true, the flowchart window will not auto select the Block when the Event " +
			"Handler fires. Affects Editor only.")]
		[FormerlySerializedAs("suppressBlockAutoSelect")]
		[SerializeField] protected bool _suppressBlockAutoSelect = false;

		protected virtual void Awake()
		{
			_fChart = GetComponent<Flowchart>();
		}

		#region Public members

		/// <summary>
		/// The parent Block which owns this Event Handler.
		/// </summary>
		public virtual IBlock ParentBlock
		{
			get
			{
				if (UnityNull.IsNullOrDestroyed(_parentBlockReference.Block))
				{
					_parentBlockReference.Block = _parentMbBlock;
				}
				return _parentBlockReference.Block;
			}
			set
			{
				_parentMbBlock = value as Block;
				_parentBlockReference.Block = value;
				_fChart = null;
				if (_parentMbBlock != null)
				{
					_fChart = _parentMbBlock.ParentFlowchart;
				}
			}
		}

		/// <summary>
		/// Whether the saved link already points at the given Block. Unlike ParentBlock, this
		/// doesn't need the Flowchart to have registered its Blocks, which a prefab asset's
		/// Flowchart never does.
		/// </summary>
		public bool IsSavedAsChildOf(Block block)
		{
			return _parentMbBlock == block && _parentBlockReference.ItemId == block.ItemId;
		}

		protected Flowchart _fChart;

		/// <summary>
		/// The Event Handler should call this method in response to the relevant event occurring.
		/// </summary>
		public virtual bool ExecuteBlock()
		{
			if (UnityNull.IsNullOrDestroyed(ParentBlock))
			{
				return false;
			}

			// If somehow the flowchart is invalid or has been disabled we don't want to continue
			if (_fChart == null || !this.gameObject.activeInHierarchy || !_fChart.isActiveAndEnabled)
			{
				string logMessage = $"Event Handler {GetType().Name} attempted to execute its block, " +
					$"but the Flowchart was not valid.";
#if UNITY_EDITOR
				Debug.LogWarning(logMessage, this);
#else
				Debug.LogWarning(logMessage);
#endif
				return false;
			}

			if (_suppressBlockAutoSelect)
			{
				ParentBlock.SuppressNextAutoSelection = true;
			}

			_fChart.ExecuteBlock(ParentBlock);
			return true;
		}

		/// <summary>
		/// Returns custom summary text for the event handler.
		/// </summary>
		public virtual string GetSummary()
		{
			return "";
		}

		#endregion

		protected virtual void OnEnable()
		{
			if (this == null || !this.IsInTheScene)
			{
				return;
			}

			// Ownership should be assigned by Block refresh/deserialization.
			if (UnityNull.IsNullOrDestroyed(ParentBlock) && _parentMbBlock != null)
			{
				ParentBlock = _parentMbBlock;
			}

			if (SetSubsOnlyInRuntime && Application.IsPlaying(this))
			{
				SetSubs(true);
			}
			else if (!SetSubsOnlyInRuntime)
			{
				SetSubs(true);
			}
		}

		// We want subclasses to have control of when they sub. Some would prefer to only
		// sub in runtime, so...
		protected virtual bool SetSubsOnlyInRuntime => true;

		/// <summary>
		/// Enable or disable any subscriptions to events.
		/// </summary>
		protected virtual void SetSubs(bool on)
		{

		}

		private bool IsInTheScene => gameObject.scene.IsValid() && !string.IsNullOrEmpty(gameObject.scene.name);

		// Not editor-only: IEventHandler requires it in player builds too
		public virtual string DisplayNameAboveBlock
		{
			get
			{
				var eventHandlerInfo = GetType().GetCustomAttribute<EventHandlerInfoAttribute>();
				if (eventHandlerInfo != null)
				{
					return eventHandlerInfo.EventHandlerName;
				}
				return GetType().Name;
			}
		}

		protected virtual void OnDisable()
		{
			if (SetSubsOnlyInRuntime && Application.IsPlaying(this))
			{
				SetSubs(false);
			}
			else if (!SetSubsOnlyInRuntime)
			{
				SetSubs(false);
			}
		}

		protected virtual void OnValidate()
		{
			if (!this.IsInTheScene)
			{
				return;
			}
			hideFlags = HideFlags.HideInInspector;
			// Seems that when this is set to execute in edit mode, OnValidate can be called
			// before Awake does. Thus, we need to ensure fChart is assigned.
			if (_fChart == null)
			{
				_fChart = GetComponent<Flowchart>();
			}
		}

		public virtual void OnBeforeSerialize()
		{

		}

		public virtual void OnAfterDeserialize()
		{
#if UNITY_EDITOR
			UnityEditor.EditorApplication.delayCall += () =>
			{
				if (this == null)
				{
					return;
				}
				OnAfterDeserializeBackwardsCompat();
			};
#endif
		}

		protected virtual void OnAfterDeserializeBackwardsCompat()
		{

		}
		protected virtual EventDispatcher EventDispatcher
		{
			get
			{
				HyphlowManager manager = HyphlowManager.S;
				if (manager == null)
				{
					return null;
				}
				return manager.EventDispatcher;
			}
		}

		/// <summary>
		/// Moves data saved by older versions (or Fungus) into the fields that replaced it.
		/// Nothing calls this for Hyphlow's own handlers anymore, since Hyphration turns
		/// them into Hyphandlers and reads their old fields itself.
		/// </summary>
		public virtual void UpgradeLegacyData()
		{

		}
	}
}
