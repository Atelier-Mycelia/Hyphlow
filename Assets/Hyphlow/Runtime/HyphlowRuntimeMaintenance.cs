using System.Collections;
using UnityEngine.Scripting;
using HyphaTweenOrder = AtMycelia.HyphaTween.MaintenanceOrder;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Hyphlow's runtime hook into the Common lib's <see cref="MaintenanceRunner"/>. Everything
    /// that has to be in place before a Flowchart can safely be instantiated is started from
    /// here, rather than from separate [RuntimeInitializeOnLoadMethod] hooks, which Unity runs
    /// in no particular order.
    /// </summary>
    [Preserve] // The runner finds this by reflection, so code stripping can't tell it's used
    public class HyphlowStartupModule : MaintenanceModule
    {
        public override int Priority => HyphlowOrder.StartPriority;

        public override IEnumerator RunStartup()
        {
            // No yielding before these: they have to be done before the first scene loads
            FlowchartRegistry.EnsureInitialized(true);
            VariableRegistry.InitializeAtRuntime();
            HyphlowRuntimeBootstrapper.Bootstrap();
            yield break;
        }
    }

    /// <summary>
    /// For other packages and games that want to time their startup relative to Hyphlow's.
    /// A <see cref="MaintenanceModule"/> with a Priority above <see cref="EndPriority"/> runs
    /// once Hyphlow is ready, as long as no module before it yields during startup.
    /// </summary>
    public static class HyphlowOrder
    {
        // The gap after HyphaTween leaves room for Hyphlow's editor-only modules, which make
        // sure the default assets exist and so have to run before this.
        internal static int StartPriority => HyphaTweenOrder.EndPriority + 10;

        public static int EndPriority => StartPriority + 1;
    }
}
