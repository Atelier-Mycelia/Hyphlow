using System;
using UnityEngine;
using UnityEngine.UI;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the user changes the value of target UI slider.
    /// Hyphandler successor to <see cref="Legacy.SliderChanged"/>.
    /// </summary>
    [EventHandlerInfo("UI",
                      "Slider Changed",
                      "The block will execute when the user changes the value of target UI slider.")]
    [Serializable]
    public class SliderChanged : SingleTargetUiHyphandler
    {
        [Tooltip("Optional. Number variable that gets the slider's new value before the Block executes.")]
        [ContentTypeConstraint(typeof(float), typeof(double))]
        [SerializeField] protected internal VariableReference _output = new VariableReference();

        public virtual VariableReference Output => _output;

        protected override string RequiredControlName => "a Slider";

        protected override bool TryStartListening()
        {
            Slider slider = FindOnTarget<Slider>();
            if (slider == null)
            {
                return false;
            }

            _subscribedTo = slider;
            _subscribedTo.onValueChanged.AddListener(OnValueChanged);
            return true;
        }

        [NonSerialized] private Slider _subscribedTo;

        protected override void StopListening()
        {
            if (_subscribedTo != null)
            {
                _subscribedTo.onValueChanged.RemoveListener(OnValueChanged);
                _subscribedTo = null;
            }
        }

        protected virtual void OnValueChanged(float newValue)
        {
            if (_output.Variable != null)
            {
                _output.SetValue(newValue);
            }

            ExecuteBlock();
        }
    }
}
