using UnityEngine.Serialization;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow.Legacy
{
    [EventHandlerInfo("UI/ButtonInGroupClicked", 
        "Button In Group Clicked",
        "Called when any buttons parented to specified GameObjects are clicked.",
        showInMenu: false)]
    [MovedFrom("AtMycelia.Hyphlow")]
    [PassesTorchTo(typeof(AtMycelia.Hyphlow.ButtonClicked))]
    public class ButtonInGroupClicked : EventHandler
    {
        [Tooltip("The buttons parented to any of these will be responded to.")]
        [SerializeField] [FormerlySerializedAs("parents")]
private GameObject[] parents;

        protected override void Awake()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            // We want a slight delay in case the buttons are programmatically
            // added to the parents at the start of the scene.
            Invoke(nameof(GatherUpButtonsBeforeSubRetoggle), 0.1f);
        }

        void GatherUpButtonsBeforeSubRetoggle()
        {
            for (int i = 0; i < parents.Length; i++)
            {
                Button[] buttons = parents[i].GetComponentsInChildren<Button>();
                for (int j = 0; j < buttons.Length; j++)
                {
                    var currentButton = buttons[j];
                    _buttons.Add(currentButton);
                }
            }

            SetSubs(false);
            SetSubs(true);
        }

        protected IList<Button> _buttons = new List<Button>();

        protected override void SetSubs(bool on)
        {
            if (!Application.isPlaying && SetSubsOnlyInRuntime)
            {
                return;
            }

            base.SetSubs(on);

            for (int i = 0; i < _buttons.Count; i++)
            {
                var currentButton = _buttons[i];
                var clickEvent = currentButton.onClick;

                if (on)
                {
                    clickEvent.AddListener(OnButtonClicked);
                }
                else
                {
                    clickEvent.RemoveListener(OnButtonClicked);
                }
            }
        }

        protected override bool SetSubsOnlyInRuntime => true;

        private void OnButtonClicked()
        {
            ExecuteBlock();
        }

#if UNITY_EDITOR
        protected override void FillSuccessor(Hyphandler successor)
        {
            base.FillSuccessor(successor);
            var next = (AtMycelia.Hyphlow.ButtonClicked)successor;
            if (parents == null || parents.Length == 0)
            {
                return;
            }

            // This handler responded to every button under each parent
            next._includeChildren = true;
            foreach (GameObject parent in parents)
            {
                next._targets.Add(AnyVariableData.Holding(new GameObjectData(parent)));
            }
        }
#endif
    }
}