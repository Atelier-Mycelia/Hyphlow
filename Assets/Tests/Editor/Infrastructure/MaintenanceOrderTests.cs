using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using NUnit.Framework;

namespace VScriptingTests.Infrastructure
{
    public class MaintenanceOrderTests
    {
        [Test]
        public void EditorModules_RunBeforeTheRuntimeStartup()
        {
            Assert.Less(MaintenanceOrder.EndPriority, HyphlowOrder.StartPriority);
        }
    }
}
