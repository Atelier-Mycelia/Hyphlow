using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// The block will execute when the user clicks any button on or under the targets.
    /// Hyphandler successor to both <see cref="Legacy.ButtonClicked"/> and
    /// <see cref="Legacy.ButtonInGroupClicked"/>.
    /// </summary>
    [EventHandlerInfo("UI",
                      "Button Clicked",
                      "The block will execute when the user clicks any button on or under the targets.")]
    [Serializable]
    public class ButtonClicked : UiHyphandler
    {
        [Tooltip("Clicking any button on any of these executes the Block")]
        [ContentTypeConstraint(typeof(GameObject), typeof(Transform), typeof(Component))]
        [SerializeField] protected List<AnyVariableData> _targets = new List<AnyVariableData>();
        [Tooltip("If true, buttons under the targets' children will also be listened to")]
        [SerializeField] protected bool _includeChildren = false;

        public virtual IList<AnyVariableData> Targets => _targets;
        public virtual bool IncludeChildren
        {
            get => _includeChildren;
            set => _includeChildren = value;
        }

        protected override string RequiredControlName => "a Button on it or its children";

        protected override bool TryStartListening()
        {
            ListenToButtons();

            // Buttons may get added under the targets as the scene starts, so look 
            // again shortly
            if (Application.isPlaying)
            {   
                var coroutine = ListenAfterDelay();
                _lateGathering = StartCoroutine(coroutine);
            }

            // With a second look pending, it's too early to say there are none
            return _subscribedTo.Count > 0 || _lateGathering != null;
        }

        /// <summary>
        /// Safe to call repeatedly; each button only gets subscribed to once.
        /// </summary>
        protected virtual void ListenToButtons()
        {
            foreach (AnyVariableData target in _targets)
            {
                GameObject holder = HolderOf(target?.BoxedValue);
                if (holder == null)
                {
                    continue;
                }

                // Inactive ones too, since they may get activated later
                var buttonsFound = holder.GetComponentsInChildren<Button>(true);
                foreach (Button button in buttonsFound)
                {
                    bool newlyRegistered = _subscribedTo.Add(button);
                    if (newlyRegistered)
                    {
                        button.onClick.AddListener(OnButtonClick);
                    }
                }
            }
        }

        [NonSerialized] private readonly HashSet<Button> _subscribedTo = new HashSet<Button>();

        private IEnumerator ListenAfterDelay()
        {
            yield return new WaitForSeconds(_listenTimeDelay);
            _lateGathering = null;
            ListenToButtons();

            if (_subscribedTo.Count == 0)
            {
                LogMissingControl();
            }
        }

        private static float _listenTimeDelay = 0.2f;

        [NonSerialized] private Coroutine _lateGathering;

        protected override void StopListening()
        {
            StopCoroutine(_lateGathering);
            _lateGathering = null;

            foreach (Button button in _subscribedTo)
            {
                if (button != null)
                {
                    button.onClick.RemoveListener(OnButtonClick);
                }
            }

            _subscribedTo.Clear();
        }

        protected virtual void OnButtonClick()
        {
            ExecuteBlock();
        }

        public override void Validate()
        {
            base.Validate();

            RemoveTargetDupes();
        }

        private void RemoveTargetDupes()
        {
            // Adding an entry in the inspector (through the built-in + button) 
            // duplicates the last one. We want to remove those dupes to avoid
            // double-listening to the same button.
            for (int i = 1; i < _targets.Count; i++)
            {
                var baseTarget = _targets[i];
                for (int j = 0; j < i; j++) 
                {
                    // We detect the dupes by checking all targs before the base, 
                    // comparing their data.
                    var secondTargetEl = _targets[j];
                    bool dupeFound = baseTarget.SharesDataWith(secondTargetEl);
                    if (baseTarget != null && dupeFound)
                    {
                        _targets.RemoveAt(i); 
                        // ^The target at index i (baseTarget) is the one later in 
                        // the list, hence why we remove that one.
                        i--;
                        break;
                    }
                }
            }
        }

        public override string GetSummary()
        {
            // GetSummary can get called many times a frame, and thus we don't 
            // want to allocate a new list each time. So we cache the names in a field.
            _cachedNames.Clear();
            foreach (AnyVariableData target in _targets)
            {
                string targetName = NameOf(target);
                if (!string.IsNullOrEmpty(targetName))
                {
                    _cachedNames.Add(targetName);
                }
            }

            return _cachedNames.Count > 0 ?
                string.Join(", ", _cachedNames) :
                NoTargetSummary;
        }

        private List<string> _cachedNames = new List<string>();
    }
}
