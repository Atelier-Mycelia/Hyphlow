using UnityEditor;
using AtMycelia.Hyphlow.EditorExt.FcWindow;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// Opens the <see cref="BlockWindow"/> when a Block is double-clicked in the Flowchart window.
    /// Lives outside the window itself because the window can only listen while it's open.
    /// </summary>
    [InitializeOnLoad]
    public static class BlockWindowOpener
    {
        static BlockWindowOpener()
        {
            FlowchartWindowSignals.DoubleClicked -= OnDoubleClicked;
            FlowchartWindowSignals.DoubleClicked += OnDoubleClicked;
        }

        private static void OnDoubleClicked(PointerEventInfo info)
        {
            var block = BlockHitTester.FindTopmostBlock(info.PanelPosition) as Block;
            if (block != null)
            {
                BlockWindow.ShowFor(block);
            }
        }
    }
}
