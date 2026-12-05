using System;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Unity's application messages, relayed by <see cref="HyphlowManager"/> so that things which
    /// aren't components can respond to them too.
    /// </summary>
    public static class ApplicationSignals
    {
        public static Action<bool> FocusChanged = delegate { };
        public static Action<bool> PauseChanged = delegate { };
        public static Action Quitting = delegate { };
    }
}
