using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.UI;

namespace AtMycelia.Hyphlow.Legacy
{
    /// <summary>
    /// The block will execute when the user finishes editing the text in the input field.
    /// </summary>
    [EventHandlerInfo("UI",
                      "End Edit",
                      "The block will execute when the user finishes editing the text in the input field.",
                      showInMenu: false)]
    [AddComponentMenu("")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.EndEdit))]
    public class EndEdit : EventHandler
    {   
        [Tooltip("The UI Input Field that the user can enter text into")]
        [SerializeField] [FormerlySerializedAs("targetInputField")]
protected InputField targetInputField;
        
        protected virtual void Start()
        {
            targetInputField.onEndEdit.AddListener(OnEndEdit);
        }
        
        protected virtual void OnEndEdit(string text)
        {
            ExecuteBlock();
        }

        #region Public members

        public override string GetSummary()
        {
            if (targetInputField != null)
            {
                return targetInputField.name;
            }

            return "Error: no targetInputField set.";
        }

        #endregion

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.EndEdit)successor;
            if (targetInputField != null)
            {
                next._target = AnyVariableData.Holding(new ComponentData(targetInputField));
            }
        }
#endif
    }
}
