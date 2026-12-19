using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Stops executing the named Block.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Stop Block",
                 "Stops executing the named Block",
                 priority: 1)]
    public class StopBlock : Hyphommand, IBlockCaller
    {
        [Tooltip("Flowchart containing the Block. If none is specified, the parent Flowchart is used.")]
        [SerializeField] protected internal Flowchart _flowchart;

        [Tooltip("Name of the Block to stop")]
        [SerializeField] protected internal StringData _blockName = new StringData("");

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_blockName);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_blockName.Value == "")
            {
                Continue();
                return;
            }

            Flowchart flowchart = _flowchart != null ?
                _flowchart :
                GetFlowchart();
            IBlock block = flowchart != null ?
                flowchart.GetBlock(_blockName.Value) :
                null;

            if (block != null && block.IsExecuting)
            {
                block.Stop();
            }
            Continue();
        }

        public override string GetSummary()
        {
            return _blockName.Value;
        }

        public override Color GetButtonColor()
        {
            return new Color32(253, 253, 150, 255);
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_blockName.VarRef, variable) || base.HasReference(variable);
        }

        public bool MayCallBlock(IBlock block)
        {
            // Same fallback as OnEnter, as most Stop Blocks leave the Flowchart empty.
            Flowchart flowchart = _flowchart != null ?
                _flowchart :
                GetFlowchart();
            if (flowchart == null)
            {
                return false;
            }

            return block == flowchart.GetBlock(_blockName.Value);
        }
    }
}
