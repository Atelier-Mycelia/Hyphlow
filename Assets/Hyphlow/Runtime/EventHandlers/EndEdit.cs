using System;
using TMPro;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the user finishes editing the text in the input field,
    /// whether that's a uGUI InputField or a TMP_InputField. Hyphandler successor to
    /// <see cref="Legacy.EndEdit"/>.
    /// </summary>
    [EventHandlerInfo("UI",
                      "End Edit",
                      "The block will execute when the user finishes editing the text in the input field.")]
    [Serializable]
    public class EndEdit : SingleTargetUiHyphandler
    {
        protected override string RequiredControlName => "an InputField or TMP_InputField";

        protected override bool TryStartListening()
        {
            _subscribedTo = FindEndEditEvent();
            _subscribedTo?.AddListener(OnEndEdit);
            return _subscribedTo != null;
        }

        private UnityEvent<string> FindEndEditEvent()
        {
            InputField uguiField = FindOnTarget<InputField>();
            if (uguiField != null)
            {
                return uguiField.onEndEdit;
            }

            TMP_InputField tmpField = FindOnTarget<TMP_InputField>();
            return tmpField != null ?
                tmpField.onEndEdit :
                null;
        }

        [NonSerialized] private UnityEvent<string> _subscribedTo;

        protected override void StopListening()
        {
            _subscribedTo?.RemoveListener(OnEndEdit);
            _subscribedTo = null;
        }

        protected virtual void OnEndEdit(string text)
        {
            ExecuteBlock();
        }
    }
}
