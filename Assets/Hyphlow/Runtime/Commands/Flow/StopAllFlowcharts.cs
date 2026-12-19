using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Stops execution of all Flowcharts in the scene.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Stop All Flowcharts",
                 "Stops execution of all Blocks in all Flowcharts in the scene.",
                 priority: 1)]
    public class StopAllFlowcharts : Hyphommand
    {
        [Tooltip("Flowcharts with any of these GameObjects as their target will not be stopped.")]
        [SerializeField] protected internal GameObjectData[] _exceptions = new GameObjectData[0];

        [Tooltip("Whether to exclude Flowcharts that are set to NOT be destroyed on load.")]
        [SerializeField] protected internal BooleanData _excludePersistentFlowcharts = new BooleanData(true);

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_excludePersistentFlowcharts);
            if (_exceptions == null)
            {
                return;
            }

            foreach (GameObjectData exception in _exceptions)
            {
                _variableDataCache.Add(exception);
            }
        }

        public override void OnEnter()
        {
            base.OnEnter();
            var inScene = FlowchartRegistry.GetSceneFlowcharts();
            for (int i = 0; i < inScene.Count; i++)
            {
                Flowchart fChart = inScene[i];
                if (ShouldStopFlowchart(fChart))
                {
                    fChart.StopAllBlocks();
                }
            }

            // If this command's own Flowchart was stopped, so was this command's Block
            if (!ShouldStopFlowchart(GetFlowchart()))
            {
                Continue();
            }
        }

        private bool ShouldStopFlowchart(Flowchart flowchart)
        {
            if (_excludePersistentFlowcharts.Value && flowchart.gameObject.scene.name == null)
            {
                return false;
            }

            if (_exceptions == null)
            {
                return true;
            }

            for (int i = 0; i < _exceptions.Length; i++)
            {
                if (_exceptions[i].Value == flowchart.gameObject)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
