using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.UI;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// The block will execute when the user changes the value of target UI slider.
    /// </summary>
    [EventHandlerInfo("UI",
                      "Slider Changed",
                      "The block will execute when the user changes the value of target UI slider.",
                      showInMenu: false)]
    [AddComponentMenu("")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.SliderChanged))]
    public class SliderChanged : EventHandler
    {
        [Tooltip("The UI Slider that the user can click on")]
        [SerializeField] [FormerlySerializedAs("targetSlider")]
protected Slider targetSlider;

        [Tooltip("Optional, this float reference will have the value filled from the onValueChanged from the ")]
        [VariableProperty(typeof(FloatVariable))]
        [SerializeField] [FormerlySerializedAs("outFloatVariable")]
protected FloatVariable outFloatVariable;

        public virtual void Start()
        {
            if (targetSlider != null)
            {
                targetSlider.onValueChanged.AddListener(ValueChangedHandler);
            }
        }

        protected virtual void ValueChangedHandler(float arg0)
        {
            if(outFloatVariable != null)
            {
                outFloatVariable.Value = arg0;
            }

            ExecuteBlock();
        }

        public override string GetSummary()
        {
            if (targetSlider != null)
            {
                return targetSlider.name;
            }

            return "Error: no targetSlider set.";
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.SliderChanged)successor;
            if (targetSlider != null)
            {
                next._target = AnyVariableData.Holding(new ComponentData(targetSlider));
            }
            LinkLegacyVariable(next._output, outFloatVariable);
        }
#endif
    }
}
