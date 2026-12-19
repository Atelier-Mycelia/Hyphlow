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
	public class EventHandler : MonoBehaviour, IEventHandler, ISerializationCallbackReceiver,
		IHandlerTorchPasser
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
		/// Hyphration runs it before a handler passes the torch, because otherwise, 
		/// the torch-passing risks having faulty or incomplete data passed along.
		/// Overrides call the base first, and leave an old field alone if it can't be
		/// moved yet.
		/// </summary>
		public virtual void UpgradeLegacyData()
		{

		}

#if UNITY_EDITOR
		/// <summary>
		/// Whether Hyphration can replace this handler with its Hyphandler successor. That's
		/// when its own class carries <see cref="PassesTorchToAttribute"/>, never because it
		/// inherits from one that does.
		/// </summary>
		public virtual bool HasTorchToPass =>
			GetType().IsDefined(typeof(PassesTorchToAttribute), inherit: false);

		/// <summary>
		/// Makes this handler's Hyphandler successor, with its settings carried over. What it
		/// hands over is shared with this handler, which is destroyed right after, and
		/// serializing the successor makes the copy.
		/// </summary>
		public virtual Hyphandler PassTheTorch()
		{
			var attribute = (PassesTorchToAttribute)System.Attribute.GetCustomAttribute(
				GetType(), typeof(PassesTorchToAttribute), inherit: false);
			if (attribute == null)
			{
				throw new System.InvalidOperationException(
					$"{GetType().Name} has no successor to pass the torch to.");
			}

			var successor = (Hyphandler)System.Activator.CreateInstance(attribute.Successor);
			successor.IsActive = enabled;
			successor._suppressBlockAutoSelect = _suppressBlockAutoSelect;
			FillSuccessor(successor);
			return successor;
		}

		/// <summary>
		/// Gives the successor what is particular to this handler. Overrides call the base first
		/// and then cast to their own successor.
		/// </summary>
		protected virtual void FillSuccessor(Hyphandler successor)
		{
		}

		/// <summary>
		/// Points the successor's reference at a legacy variable component. The link is by id,
		/// so it survives the variable's own migration, which is why handlers convert first.
		/// </summary>
		protected void LinkLegacyVariable(VariableReference reference, Variable legacy)
		{
			if (Variable.CanBeLinkedTo(legacy))
			{
				reference.Variable = legacy;
			}
			else if (legacy != null)
			{
				WarnAboutUnlinkable(legacy);
			}
		}

		protected void WarnAboutUnlinkable(Variable legacy)
		{
			Debug.LogWarning($"Couldn't carry over the reference to variable " +
				$"'{legacy.Key}': it has no id yet.", this);
		}
#endif
	}
}
