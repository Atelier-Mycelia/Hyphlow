using System.Collections;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartLifecycle
{
    /// <summary>
    /// Covers the real ticker (added by the HyphlowManager) driving a tick-based Hyphandler.
    /// </summary>
    public class UpdateTickHyphandlerTests
    {
        private GameObject _fcHolder;
        private Flowchart _flowchart;
        private int _execStartedCount;

        [TearDown]
        public void TearDown()
        {
            if (_flowchart != null)
            {
                _flowchart.OnTearDown();
            }

            UnityObj.DestroyImmediate(_fcHolder);

            // Might've been created by the Flowchart during the test
            EventSystem evSys = UnityObj.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
            if (evSys != null)
            {
                UnityObj.DestroyImmediate(evSys.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator UpdateTickHyphandler_KeepsExecutingItsBlockUntilDisabled()
        {
            FlowchartRegistry.EnsureInitialized(true);
            _execStartedCount = 0;
            _fcHolder = new GameObject("UpdateTickHyphandlerTests_Flowchart");
            _flowchart = _fcHolder.AddComponent<Flowchart>();
            _flowchart.AlwaysKeepGuid = false;
            var block = _flowchart.CreateBlock(Vector2.zero) as Block;

            // A Block with no Commands refuses to execute, so give it something harmless to run
            Label label = _fcHolder.AddComponent<Label>();
            block.Add(label, triggerSignals: false);
            block.ExecStarted += _ => _execStartedCount++;
            block.EventHandler = new UpdateTick();

            yield return null;
            yield return null;
            yield return null;
            Assert.Greater(_execStartedCount, 1);

            block.enabled = false;
            int countWhenDisabled = _execStartedCount;
            yield return null;
            yield return null;

            Assert.AreEqual(countWhenDisabled, _execStartedCount);
        }
    }
}
