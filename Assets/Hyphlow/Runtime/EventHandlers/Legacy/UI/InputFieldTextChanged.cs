using UnityEngine.Serialization;
using UnityEngine;
using UnityEngine.UI;


namespace AtMycelia.Hyphlow.Legacy
{
    [EventHandlerInfo("UI",
        "InputFieldTextChanged",
        "Executes this block when an input field's text changes.",
        showInMenu: false)]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.InputFieldTextChanged))]
    public class InputFieldTextChanged : EventHandler
    {
        [SerializeField] [VariableProperty(typeof(GameObjectVariable))]
[FormerlySerializedAs("inputFieldHolder")]
        protected GameObjectVariable inputFieldHolder;

        [SerializeField] [VariableProperty(typeof(StringVariable))]
[FormerlySerializedAs("output")]
        protected StringVariable output;

        protected override void Awake()
        {
            base.Awake();
            RegisterInputField();
        }

        protected virtual void RegisterInputField()
        {
            if (inputFieldHolder == null || inputFieldHolder.Value == null)
            {
                Debug.LogError($"[InputFieldTextChanged EventHandler]: Missing input field holder in Flowchart {_fChart.name}, Block {ParentBlock.BlockName}");
                return;
            }

            field = inputFieldHolder.Value.GetComponent<InputField>();
        }

        protected InputField field;

        protected override void SetSubs(bool on)
        {
            base.SetSubs(on);
            if (field == null)
            {
                return;
            }

            if (on)
            {
                field.onValueChanged.AddListener(OnTextChanged);
            }
            else
            {
                field.onValueChanged.RemoveListener(OnTextChanged);
            }
        }

        protected virtual void OnTextChanged(string newText)
        {
            output.Value = newText;
            ExecuteBlock();
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.InputFieldTextChanged)successor;
            // The holder was a GameObject variable, so the target becomes one that uses it
            if (inputFieldHolder != null)
            {
                var holder = new GameObjectData();
                LinkLegacyVariable(holder.BackingVarRef, inputFieldHolder);
                next._target = AnyVariableData.Holding(holder);
            }
            LinkLegacyVariable(next._output, output);
        }
#endif
    }
}