using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the desired OnApplication message is received.
    /// Hyphandler successor to <see cref="Legacy.ApplicationState"/>.
    /// </summary>
    [EventHandlerInfo("MonoBehaviour",
                      "Application",
                      "The block will execute when the desired OnApplication message is received.")]
    [Serializable]
    public class ApplicationState : Hyphandler
    {
        // Values match the legacy handler's, so its data can be carried over as is
        [Flags]
        public enum ApplicationMessageFlags
        {
            OnApplicationGetFocus = 1 << 0,
            OnApplicationLoseFocus = 1 << 1,
            OnApplicationPause = 1 << 2,
            OnApplicationResume = 1 << 3,
            OnApplicationQuit = 1 << 4,
        }

        [Tooltip("Which of the Application messages to trigger on.")]
        [SerializeField]
        [EnumFlag("Fire On")]
        protected internal ApplicationMessageFlags _fireOn = ApplicationMessageFlags.OnApplicationQuit;

        public virtual ApplicationMessageFlags FireOn
        {
            get => _fireOn;
            set => _fireOn = value;
        }

        protected override void SetSubs(bool on)
        {
            base.SetSubs(on);
            ApplicationSignals.FocusChanged -= OnFocusChanged;
            ApplicationSignals.PauseChanged -= OnPauseChanged;
            ApplicationSignals.Quitting -= OnQuitting;

            if (on)
            {
                ApplicationSignals.FocusChanged += OnFocusChanged;
                ApplicationSignals.PauseChanged += OnPauseChanged;
                ApplicationSignals.Quitting += OnQuitting;
            }
        }

        private void OnFocusChanged(bool focused)
        {
            ApplicationMessageFlags message = focused ?
                ApplicationMessageFlags.OnApplicationGetFocus :
                ApplicationMessageFlags.OnApplicationLoseFocus;
            OnMessage(message);
        }

        protected virtual void OnMessage(ApplicationMessageFlags message)
        {
            bool shouldRespond = (_fireOn & message) != 0 && CanRespond;
            if (shouldRespond)
            {
                ExecuteBlock();
            }
        }

        private void OnPauseChanged(bool paused)
        {
            var message = paused ?
                ApplicationMessageFlags.OnApplicationPause :
                ApplicationMessageFlags.OnApplicationResume;
            OnMessage(message);
        }

        private void OnQuitting() => OnMessage(ApplicationMessageFlags.OnApplicationQuit);

        public override string GetSummary()
        {
            return _fireOn == 0 ?
                "Error: no application message chosen." :
                _fireOn.ToString();
        }
    }
}
