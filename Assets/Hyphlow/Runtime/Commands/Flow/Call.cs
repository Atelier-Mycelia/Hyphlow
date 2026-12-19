using System;
using System.Collections.Generic;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Supported modes for calling a block.
    /// </summary>
    public enum CallMode
    {
        /// <summary> Stop executing the current block after calling. </summary>
        Stop,
        /// <summary> Continue executing the current block after calling  </summary>
        Continue,
        /// <summary> Wait until the called block finishes executing, then continue executing current block. </summary>
        WaitUntilFinished,
        /// <summary> Stop executing the current block before attempting to call. This allows for circular calls within the same frame </summary>
        StopThenCall,

        /// <summary>
        /// Mainly for debug. In production, functions the same as Stop.
        /// </summary>
        Null,
    }

    /// <summary>
    /// Execute another block in the same Flowchart as the command, or in a different Flowchart.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Call",
                 "Execute another block in the same Flowchart as the command, or in a different Flowchart.",
                 priority: 1)]
    public class Call : Hyphommand, IBlockCaller
    {
        [Tooltip("Block to start executing.")]
        [SerializeField] protected internal BlockReference _targetBlockReference = new BlockReference();

        [Tooltip("Label to start execution at. Takes priority over startIndex.")]
        [SerializeField] protected internal StringData _startLabel = new StringData();

        [Tooltip("Command index to start executing")]
        [SerializeField] protected internal IntegerData _startIndex = new IntegerData(0);

        [Tooltip("Select if the calling block should stop or continue executing commands, " +
            "or wait until the called block finishes.")]
        [SerializeField] protected internal CallMode _callMode = CallMode.WaitUntilFinished;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_startLabel);
            _variableDataCache.Add(_startIndex);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            if (_callMode == CallMode.Null)
            {
                _logMessage = $"{LocationIdentifier}: CallMode is set to Null. This is not a " +
                    "valid mode for production. Skipping the Call.";
                Debug.LogWarning(_logMessage);
                Continue();
                return;
            }

            IBlock targetBlock = _targetBlockReference.Block;
            if (targetBlock != null)
            {
                if (TryHandleCallingOwnBlock(targetBlock) || !TryFreeUp(targetBlock))
                {
                    return;
                }

                CallBlock(targetBlock);
            }

            if (_callMode == CallMode.Stop)
            {
                OnExit();
                ParentBlock.Stop();
            }
            else if (_callMode == CallMode.Continue)
            {
                Continue();
            }
        }

        private bool TryHandleCallingOwnBlock(IBlock targetBlock)
        {
            bool callingOwnParent = UnityNull.IsAlive(ParentBlock) && targetBlock.Equals(ParentBlock);
            if (callingOwnParent)
            {
                // The call mode doesn't matter here: it just goes back to the first command
                Continue(0);
            }

            return callingOwnParent;
        }

        // False when the Block is running and must be left alone, which also continues this Command
        private bool TryFreeUp(IBlock targetBlock)
        {
            if (!targetBlock.IsExecuting)
            {
                return true;
            }

            if (_callMode == CallMode.StopThenCall)
            {
                targetBlock.Stop();
                return true;
            }

            _logMessage = $"{LocationIdentifier}: {targetBlock.BlockName} is already running.";
            Debug.LogWarning(_logMessage);
            Continue();
            return false;
        }

        private void CallBlock(IBlock targetBlock)
        {
            Action onComplete = null;
            if (_callMode == CallMode.WaitUntilFinished)
            {
                onComplete = Continue;
            }

            Flowchart targetFlowchart = _targetBlockReference.BlockOwner as Flowchart;
            if (targetFlowchart == null)
            {
                return;
            }

            if (_callMode == CallMode.StopThenCall)
            {
                OnExit();
                ParentBlock.Stop();
            }

            targetFlowchart.ExecuteBlock(targetBlock, FindStartIndex(targetBlock), onComplete);
        }

        private int FindStartIndex(IBlock targetBlock)
        {
            int result = _startIndex.Value;
            if (!string.IsNullOrEmpty(_startLabel.Value))
            {
                int labelIndex = targetBlock.GetLabelIndex(_startLabel.Value);
                if (labelIndex != -1)
                {
                    result = labelIndex;
                }
            }

            return result;
        }

        public override void GetConnectedBlocks(ref IList<IBlock> connectedBlocks)
        {
            IBlock targetBlock = _targetBlockReference.Block;
            if (targetBlock != null)
            {
                connectedBlocks.Add(targetBlock);
            }
        }

        public override string GetSummary()
        {
            return $"{GetSummaryFor(_targetBlockReference.Block)} : {_callMode}";
        }

        private string GetSummaryFor(IBlock block)
        {
            if (block == null)
            {
                return "<None>";
            }

            string blockName = Shorten(block.BlockName);
            Flowchart blockFlowchart = block.ParentFlowchart;
            bool belongsToAnotherFlowchart = blockFlowchart != null &&
                blockFlowchart != GetFlowchart();
            string flowchartName = belongsToAnotherFlowchart ?
                Shorten(blockFlowchart.name) :
                "this";

            return $"{flowchartName}.{blockName}";
        }

        private static string Shorten(string text)
        {
            return text.Length > 18 ?
                text.Substring(0, 15) + "..." :
                text;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_startLabel.VarRef, variable) ||
                ReferenceEquals(_startIndex.VarRef, variable) ||
                base.HasReference(variable);
        }

        public bool MayCallBlock(IBlock block)
        {
            return ReferenceEquals(block, _targetBlockReference.Block);
        }
    }
}
