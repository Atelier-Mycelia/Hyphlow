using UnityEngine;
using UnityObj = UnityEngine.Object;
using LegacyBlock = AtMycelia.Hyphlow.Block;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// A simple struct wrapping a reference to an Amanita Block. Allows for BlockReferenceDrawer. 
    /// This is the recommended way to directly reference an Amanita block in external C# scripts,
    /// as it will give you an inspector field that gives a drop down of all the blocks on a 
    /// Flowchart, in a similar way to what you would expect from selecting a Block on a Command.
    /// 
    /// If you want to showup in the Callers section of the Block, ensure your MonoBehaviours 
    /// that have these also implement IBlockCaller.
    /// </summary>
    [System.Serializable]
    public class BlockReference
    {
        [SerializeField] private byte _itemId = _InvalidId;
        [SerializeField] private UnityObj _owningSource;

        private static readonly byte _InvalidId = LegacyBlock.InvalidId;
        public byte ItemId
        {
            get { return _itemId; }
        }

        public IBlockSource BlockOwner
        {
            get
            {
                RefreshOwner();
                return _blockOwner;
            }
            set
            {
                _blockOwner = value;
                _owningSource = value as UnityObj;
            }
        }

        protected virtual void RefreshOwner()
        {
            // The saved source can change without going through the BlockOwner setter (the
            // Inspector writes it directly, as can Undo), so the cache has to keep up.
            // A destroyed source still passes the `is` check (it's a "fake null" C# object),
            // so Unity's null check has to come first; otherwise a destroyed Flowchart would
            // keep being used as the owner. The saved field itself is left as it is.
            bool sourceIsAlive = _owningSource != null;
            if (sourceIsAlive && _owningSource is IBlockSource savedOwner)
            {
                _blockOwner = savedOwner;
            }
            else if (_blockOwner is UnityObj)
            {
                // The saved source was cleared or destroyed. (An owner that isn't a Unity
                // object is never saved, so one of those is left alone.)
                _blockOwner = null;
            }
        }

        private IBlockSource _blockOwner;

        public IBlock Block
        {
            get
            {
                RefreshOwner();
                if (_itemId == _InvalidId || _blockOwner == null)
                {
                    return null;
                }

                return _blockOwner.GetBlock(_itemId);
            }
            set
            {
                if (value == null)
                {
                    _itemId = _InvalidId;
                    BlockOwner = null;
                }
                else
                {
                    _itemId = value.ItemId;
                    BlockOwner = value.ParentFlowchart;
                }
            }
        }

        public void Refresh()
        {
            RefreshOwner();
        }

        public override string ToString()
        {
            string result = Block == null ? 
                "No Block" : 
                $"Block: {Block.BlockName} (ID: {Block.ItemId})";

            return result;
        }

    }

}