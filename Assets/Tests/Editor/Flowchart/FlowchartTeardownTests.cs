using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// A Flowchart going away (its scene closing, Play Mode ending) isn't its variables
    /// being deleted, so nothing listening for deletions should hear about it.
    /// </summary>
    public class FlowchartTeardownTests
    {
        private int _removedSignalCount;

        [Test]
        public void DestroyingAFlowchart_DoesNotReportItsVariablesAsRemoved()
        {
            var holder = new GameObject("FlowchartTeardownTests");
            holder.hideFlags = HideFlags.HideAndDontSave;
            var flowchart = holder.AddComponent<Flowchart>();
            flowchart.AddNewVariable("first", 1);
            flowchart.AddNewVariable("second", 2);

            _removedSignalCount = 0;
            VariableSignals.VariableRemoved += CountRemoved;
            try
            {
                UnityObj.DestroyImmediate(holder);
            }
            finally
            {
                VariableSignals.VariableRemoved -= CountRemoved;
            }

            Assert.AreEqual(0, _removedSignalCount);
        }

        private void CountRemoved(IVariable variable)
        {
            _removedSignalCount++;
        }
    }
}
