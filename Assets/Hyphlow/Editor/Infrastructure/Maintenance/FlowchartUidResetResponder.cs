using System.Collections.Generic;
using AtMycelia.EditorExt;
using UnityEditor;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// FlowchartRegistry is keyed by UniqueId, so it has to catch up when CommonLib gives a
    /// Flowchart a new one (as happens to duplicates).
    /// </summary>
    [InitializeOnLoad]
    internal static class FlowchartUidResetResponder
    {
        static FlowchartUidResetResponder()
        {
            UniqueIdSignals.UidsReset -= OnUidsReset;
            UniqueIdSignals.UidsReset += OnUidsReset;
        }

        private static void OnUidsReset(IReadOnlyList<UniqueIdChange> changes)
        {
            for (int i = 0; i < changes.Count; i++)
            {
                if (changes[i].Target is Flowchart)
                {
                    FlowchartRegistry.Recapture();
                    return;
                }
            }
        }
    }
}
