using AtMycelia.Hyphlow.EditorExt;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow
{
	[DisallowMultipleComponent]
	[ExecuteInEditMode]
	public class BlockManagerComponent : MonoBehaviour, IBlockManager, IDisposable, IBlockCreator
	{
		[SerializeField, HideInInspector] private BlockManager _blockManager = new BlockManager();
		[SerializeField, HideInInspector] private Flowchart _cachedFlowchart;

		protected virtual void Awake()
		{
			Refresh();
		}

		public virtual void Refresh()
		{
			EnsureOwner();

			_blockManager.ClearBlocks(false);

			RegisterOurBlocksIntoTheManager();
			void RegisterOurBlocksIntoTheManager()
			{
				// At some point, we'll have to change this to take the poco vers into account,
				// but for now, we just want to make sure that the legacy Blocks on this
				// GameObject are registered.
				IList<Block> blocksOnGameObject = GetComponents<Block>();
				_blockManager.AddRange(blocksOnGameObject, false);
			}

			_hasRegisteredBlocks = true;
		}

		private bool _hasRegisteredBlocks;

		/// <summary>
		/// The manager, with this GameObject's Blocks registered in it. Awake does that
		/// normally, but it never runs on a prefab asset or an inactive object, whose saved
		/// list can be empty or out of date.
		/// </summary>
		private BlockManager Manager
		{
			get
			{
				if (!_hasRegisteredBlocks)
				{
					Refresh();
				}

				return _blockManager;
			}
		}

		protected virtual void EnsureOwner()
		{
			if (Owner == this)
			{
				Owner = null;
			}

			if (Owner != null)
			{
				return;
			}

			if (_cachedFlowchart == null)
			{
				_cachedFlowchart = GetComponent<Flowchart>();
			}

			if (_cachedFlowchart != null)
			{
				Owner = _cachedFlowchart;
			}
		}

		public virtual UnityObj Owner
		{
			get => _blockManager.BlockOwner;
			set => _blockManager.BlockOwner = value;
		}

		protected virtual void OnEnable()
		{
			Refresh();
		}

		#region Most delegations to underlying manager
		public virtual IReadOnlyList<IBlock> Blocks => Manager.Blocks;
		
		public virtual bool Contains(IBlock block) => 
			Manager.Contains(block);
		public virtual bool Add(IBlock block, bool triggerSignals) => 
			Manager.Add(block, triggerSignals);
		public virtual bool Remove(IBlock block, bool triggerSignals) => 
			Manager.Remove(block, triggerSignals);
		public virtual bool RemoveBlockWithId(byte id, bool triggerSignals) => 
			Manager.RemoveBlockWithId(id, triggerSignals);
		public virtual bool ClearBlocks(bool triggerSignals) => 
			Manager.ClearBlocks(triggerSignals);

		public IBlock GetBlock(byte id) => Manager.GetBlock(id);
		public IBlock GetBlock(string name) => Manager.GetBlock(name);
		public bool Contains(ICommand cmd) => Manager.Contains(cmd);
		public ICommand GetCommandWithId(byte id) => Manager.GetCommandWithId(id);

		public bool Remove(ICommand cmd, bool triggerSignals = true) => 
			Manager.Remove(cmd, triggerSignals);
		public bool RemoveAllCommands(bool triggerSignals = true) => Manager.RemoveAllCommands(triggerSignals);
		public bool RemoveCommandWithId(byte id, bool triggerSignals) =>
			Manager.RemoveCommandWithId(id, triggerSignals);

		public int BlockCount => Manager.Blocks.Count;

		public UnityObj BlockOwner { get => _blockManager.BlockOwner; set => _blockManager.BlockOwner = value; }

		public IReadOnlyList<ICommand> Commands => Manager.Commands;
		#endregion

		public virtual void Dispose()
		{
			Owner = null;
			_cachedFlowchart = null;
			_blockManager?.Dispose();
		}

		protected virtual void OnDestroy()
		{
			Dispose();
		}

		public IBlock CreateBlock(Vector2 position, string blockName = null, bool triggerSignals = true)
		{
			bool creatingFirstBlock = Manager.BlockCount == 0;

			DecideOnBlockName();
			void DecideOnBlockName()
			{
				if (creatingFirstBlock)
				{
					blockName ??= DefaultConfig.FirstBlockName;
				}
				else
				{
					blockName ??= DefaultConfig.NewBlockName;
				}
			}

			Block created = gameObject.AddComponent<Block>();
#if UNITY_EDITOR
			created._NodeRect = new Rect(position, DefaultConfig.BlockSize);
#endif
			created.Scope = DefaultConfig.NewBlockScope;

			Manager.Add(created, triggerSignals);

			if (creatingFirstBlock)
			{
				ApplyConfiguredEventHandlerToFirstBlock(created);
			}

			BlockSignals.BlockCreated(created);
			return created;
		}

		private void ApplyConfiguredEventHandlerToFirstBlock(IBlock block)
		{
			// TODO: Set up the UI so the user can make a proper choice without
			// needing to get too technical. For now, do nothing.
		}

		protected static FlowchartGlobalDefaults DefaultConfig => FlowchartGlobalDefaults.S;

		public IList<IBlock> CreateMultiBlocks(IList<Vector2> positions)
		{
			IList<IBlock> results = new List<IBlock>(positions.Count);
			for (int i = 0; i < positions.Count; i++)
			{
				IBlock blockCreated = CreateBlock(positions[i]);
				results.Add(blockCreated);
			}
			return results;
		}

		public byte NextValidId()
		{
			return Manager.NextValidId();
		}

		public void ResetCommands()
		{
			Manager.ResetCommands();
		}

		public virtual string Name
		{
			get => name;
			set => name = value;
		}
	}
}