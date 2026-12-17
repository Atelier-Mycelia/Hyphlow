using System;
using System.Collections.Generic;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Stops execution of all Blocks in a Flowchart.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Stop Flowchart",
                 "Stops execution of all Blocks in a Flowchart",
                 priority: 1)]
    public class StopFlowchart : Hyphommand
    {
        [Tooltip("Stop all executing Blocks in the Flowchart that contains this command")]
        [SerializeField] protected internal bool _stopParentFlowchart;

        [Tooltip("Stop all executing Blocks in a list of target Flowcharts")]
        [SerializeField] protected internal List<Flowchart> _targetFlowcharts = new List<Flowchart>();

        public override void OnEnter()
        {
            base.OnEnter();
            for (int i = 0; i < _targetFlowcharts.Count; i++)
            {
                Flowchart target = _targetFlowcharts[i];
                if (target != null)
                {
                    target.StopAllBlocks();
                }
            }

            // Stopping everything but ourselves first makes sense, even though this
            // command's own logic doesn't depend on the order
            if (_stopParentFlowchart)
            {
                GetFlowchart().StopAllBlocks();
            }

            // This Flowchart might not be the one stopped, so keep going
            Continue();
        }

        public override bool IsReorderableArray(string propertyName)
        {
            return propertyName == nameof(_targetFlowcharts);
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
