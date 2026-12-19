using System;
using UnityEngine;
using UnityEngine.UI;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the state of the target UI toggle changes.
    /// Hyphandler successor to <see cref="Legacy.ToggleChanged"/>.
    /// </summary>
    [EventHandlerInfo("UI",
                      "Toggle Changed",
                      "The block will execute when the state of the target UI toggle changes.")]
    [Serializable]
    public class ToggleChanged : SingleTargetUiHyphandler
    {
        [Tooltip("Optional. Boolean variable that gets the toggle's new state before the Block executes.")]
        [ContentTypeConstraint(typeof(bool))]
        [SerializeField] protected internal VariableReference _output = new VariableReference();

        public virtual VariableReference Output => _output;

        protected override string RequiredControlName => "a Toggle";

        protected override bool TryStartListening()
        {
            Toggle toggle = FindOnTarget<Toggle>();
            if (toggle == null)
            {
                return false;
            }

            _subscribedTo = toggle;
            _subscribedTo.onValueChanged.AddListener(OnValueChanged);
            return true;
        }

        [NonSerialized] private Toggle _subscribedTo;

        protected override void StopListening()
        {
            if (_subscribedTo != null)
            {
                _subscribedTo.onValueChanged.RemoveListener(OnValueChanged);
                _subscribedTo = null;
            }
        }

        protected virtual void OnValueChanged(bool newState)
        {
            if (_output.Variable != null)
            {
                _output.SetValue(newState);
            }

            ExecuteBlock();
        }
    }
}
