using System.Collections;
using AtMycelia;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;

namespace VScriptingTests.FlowchartLifecycle
{
    public class RuntimeStartupOrderTests
    {
        [Test]
        public void ModuleAfterHyphlow_FindsManagerDuringStartup()
        {
            Assert.IsTrue(AfterHyphlowProbeModule.HasRun);
            Assert.IsTrue(AfterHyphlowProbeModule.FoundManager);
        }

        [Test]
        public void Startup_LeavesOneManagerUnderTheAtMyceliaRoot()
        {
            HyphlowManager[] managers = Object.FindObjectsByType<HyphlowManager>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            Assert.AreEqual(1, managers.Length);
            Assert.AreSame(GameObjectRootBootstrapper.Root.transform, managers[0].transform.parent);
        }
    }

    /// <summary>
    /// Stands in for a game's own startup module, noting what it could see when it ran.
    /// </summary>
    public class AfterHyphlowProbeModule : MaintenanceModule
    {
        public override int Priority => HyphlowOrder.EndPriority + 1;

        public static bool HasRun { get; private set; }
        public static bool FoundManager { get; private set; }

        public override IEnumerator RunStartup()
        {
            HasRun = true;
            FoundManager = HyphlowManager.S != null;
            yield break;
        }
    }
}
