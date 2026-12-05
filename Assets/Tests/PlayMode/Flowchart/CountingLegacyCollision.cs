using AtMycelia.Hyphlow;

namespace VScriptingTests.FlowchartStructure
{
    [EventHandlerInfo("TestOnly", "Counting Legacy Collision", "", showInMenu: false, isTest: true)]
    public class CountingLegacyCollision : AtMycelia.Hyphlow.Legacy.Collision
    {
        public int Executions { get; private set; }

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }
}
