using System;
using System.Collections;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the Flowchart game object is enabled.
    /// Hyphandler successor to <see cref="Legacy.FlowchartEnabled"/>.
    /// </summary>
    [EventHandlerInfo("Scene",
                      "Flowchart Enabled",
                      "The block will execute when the Flowchart game object is enabled.")]
    [Serializable]
    public class FlowchartEnabled : Hyphandler
    {
        protected override void SetSubs(bool on)
        {
            base.SetSubs(on);
            StopCoroutine(_pending);
            _pending = null;

            if (on)
            {
                var routine = ExecuteNextFrame();
                _pending = StartCoroutine(routine);
            }
        }

        [NonSerialized] private Coroutine _pending;

        // Blocks run their commands through coroutines, which Unity can be unreliable about while
        // the object is still in the middle of being enabled
        private IEnumerator ExecuteNextFrame()
        {
            yield return null;
            _pending = null;
            if (CanRespond)
            {
                ExecuteBlock();
            }
        }
    }
}
