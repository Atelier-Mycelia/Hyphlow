using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Plain C# successor to the MonoBehaviour <see cref="EventHandler"/>. Lives inside its
    /// Block through [SerializeReference] instead of being a component of its own, which keeps
    /// scenes smaller and skips the MonoBehaviour overhead.
    ///
    /// Since it isn't a component, Unity doesn't drive it. Its host Block is expected to:
    /// <list type="bullet">
    /// <item>assign <see cref="ParentBlock"/> after deserializing (it isn't serialized, which
    /// avoids a reference from the handler back to its own container)</item>
    /// <item>call <see cref="Enable"/> / <see cref="Disable"/> from its own OnEnable / OnDisable</item>
    /// <item>call <see cref="Validate"/> from its own OnValidate (editor only)</item>
    /// </list>
    ///
    /// To make one: subclass this, mark the subclass [Serializable] (that attribute isn't
    /// inherited), add an <see cref="EventHandlerInfoAttribute"/> (the same one legacy handlers
    /// use), subscribe to whatever event you
    /// respond to in <see cref="SetSubs"/>, and call <see cref="ExecuteBlock"/> when it fires.
    /// Handlers that relied on Unity messages (OnMouseDown, Update...) need a notifier component
    /// to subscribe to instead, like the physics handlers' PhysicsEventNotifier.
    ///
    /// [SerializeReference] stores the full type name, so a renamed or moved subclass needs
    /// [MovedFrom] or existing data will fail to load.
    /// </summary>
    [Serializable]
    public abstract class Hyphandler : IEventHandler
    {
        [Tooltip("Turn off to keep the Event Handler and its settings without it responding " +
            "to anything.")]
        [SerializeField] protected bool _isActive = true;

        [Tooltip("If true, the flowchart window will not auto select the Block when the Event " +
            "Handler fires. Affects Editor only.")]
        [SerializeField] protected internal bool _suppressBlockAutoSelect = false;


        #region Ownership

        /// <summary>
        /// The Block that owns this handler. Assigned by that Block; not serialized. The Block sets
        /// it during deserialization, so overrides mustn't touch the Unity API.
        /// </summary>
        public virtual IBlock ParentBlock
        {
            get { return _parentBlock; }
            set { _parentBlock = value; }
        }

        [NonSerialized] protected IBlock _parentBlock;

        protected Flowchart ParentFlowchart => UnityNull.IsAlive(_parentBlock) ?
            _parentBlock.ParentFlowchart :
            null;

        /// <summary>
        /// The GameObject the handler effectively sits on, for subclasses that need one to
        /// watch or attach notifiers to by default.
        /// </summary>
        protected GameObject HostGameObject
        {
            get
            {
                Flowchart flowchart = ParentFlowchart;
                return flowchart != null ? 
                flowchart.gameObject : 
                null;
            }
        }

        #endregion

        #region Targets

        /// <summary>
        /// The GameObject a target value refers to, or null if there isn't a living one.
        /// </summary>
        protected static GameObject HolderOf(object targetValue)
        {
            // The cast to UnityObj makes the null check catch destroyed objects too
            if (targetValue as UnityObj == null)
            {
                return null;
            }

            return targetValue is Component component && component != null ?
                component.gameObject :
                targetValue as GameObject;
        }

        /// <summary>
        /// What to call a target in summaries, or null if it isn't set.
        /// </summary>
        protected static string NameOf(AnyVariableData target)
        {
            IVariable variable = target?.VarRef;
            if (variable != null)
            {
                return variable.Key;
            }

            UnityObj value = target?.BoxedValue as UnityObj;
            return value != null ?
                value.name :
                null;
        }

        #endregion

        #region Lifecycle (driven by the host Block)

        /// <summary>
        /// The counterpart of a legacy handler component's enabled state. An inactive handler
        /// never subscribes to its events.
        /// </summary>
        public bool IsActive
        {
            get => _isActive;
            set
            {
                _isActive = value;
                if (_parentBlock is Block block && block != null)
                {
                    block.SyncHyphandlerSubscription();
                }
            }
        }

        /// <summary>
        /// Whether the handler is currently subscribed to its events.
        /// </summary>
        public bool IsEnabled { get; private set; }

        /// <summary>
        /// Subscribes to the handler's events if it's allowed to right now. Safe to call
        /// more than once.
        /// </summary>
        public virtual void Enable()
        {
            if (IsEnabled || !_isActive || !CanSubscribe)
            {
                return;
            }

            SetSubs(true);
            IsEnabled = true;
        }

        private bool CanSubscribe
        {
            get
            {
                if (UnityNull.IsNullOrDestroyed(_parentBlock) || !IsInTheScene)
                {
                    return false;
                }

                return !SetSubsOnlyInRuntime || Application.isPlaying;
            }
        }

        // Prefab assets have no valid scene, and Prefab Mode puts prefabs in a preview scene;
        // neither should react to anything. Unsaved scenes (which have no name) still count.
        private bool IsInTheScene
        {
            get
            {
                GameObject host = HostGameObject;
                if (host == null || !host.scene.IsValid())
                {
                    return false;
                }

#if UNITY_EDITOR
                if (UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(host.scene))
                {
                    return false;
                }
#endif
                return true;
            }
        }

        /// <summary>
        /// For events that can arrive often, or after the handler's been disabled: false when
        /// responding would be pointless, so callers can stay quiet instead of having
        /// <see cref="ExecuteBlock"/> warn each time.
        /// </summary>
        protected bool CanRespond
        {
            get
            {
                Flowchart flowchart = ParentFlowchart;
                return IsEnabled && flowchart != null && flowchart.isActiveAndEnabled;
            }
        }

        /// <summary>
        /// Some handlers would rather not react to anything in edit mode, so they only subscribe
        /// while playing. Override to return false for ones that should work in edit mode too.
        /// </summary>
        protected virtual bool SetSubsOnlyInRuntime => true;

        /// <summary>
        /// Unsubscribes from the handler's events. Safe to call more than once.
        /// </summary>
        public virtual void Disable()
        {
            if (!IsEnabled)
            {
                return;
            }

            SetSubs(false);
            IsEnabled = false;
        }

        /// <summary>
        /// Subscribe to (or unsubscribe from) whatever this handler responds to.
        /// </summary>
        protected virtual void SetSubs(bool on)
        {

        }

        /// <summary>
        /// Editor-only sanity checks (clamping values and such). Called from the host's OnValidate.
        /// </summary>
        public virtual void Validate()
        {

        }

        #endregion

        #region Execution

        /// <summary>
        /// Subclasses call this when their event occurs.
        /// </summary>
        public virtual bool ExecuteBlock()
        {
            if (UnityNull.IsNullOrDestroyed(_parentBlock))
            {
                return false;
            }

            string logMessage = null;
            
            Flowchart flowchart = ParentFlowchart;
            // If somehow the flowchart is invalid or has been disabled we don't want to continue
            if (flowchart == null || !flowchart.isActiveAndEnabled)
            {
                logMessage = $"{GetType().Name} attempted to execute its Block, " +
                    "but the Flowchart was not valid.";
                Debug.LogWarning(logMessage, flowchart);
                return false;
            }

            if (!this.IsEnabled)
            {
                logMessage = $"{GetType().Name} attempted to execute its Block, " +
                    "but the handler was not enabled.";
                Debug.LogWarning(logMessage, flowchart);
                return false;
            }

            if (_suppressBlockAutoSelect)
            {
                _parentBlock.SuppressNextAutoSelection = true;
            }

            flowchart.ExecuteBlock(_parentBlock);
            return true;
        }

        /// <summary>
        /// Runs a coroutine on the parent Flowchart, since a POCO can't run its own. It stops
        /// when the Flowchart's GameObject is deactivated. Returns null when there's no active
        /// GameObject to run on.
        /// </summary>
        protected Coroutine StartCoroutine(IEnumerator routine)
        {
            Flowchart flowchart = ParentFlowchart;
            // Not isActiveAndEnabled: as a scene loads, the Block (and so this) can get enabled
            // before the Flowchart does
            if (flowchart == null || !flowchart.gameObject.activeInHierarchy)
            {
                return null;
            }

            return flowchart.StartCoroutine(routine);
        }

        protected void StopCoroutine(Coroutine coroutine)
        {
            Flowchart flowchart = ParentFlowchart;
            if (flowchart != null && coroutine != null)
            {
                flowchart.StopCoroutine(coroutine);
            }
        }

        #endregion

        #region Display

        /// <summary>
        /// Custom summary text for the handler, shown in the BlockWindow's Trigger section.
        /// </summary>
        public virtual string GetSummary()
        {
            return "";
        }

        public virtual string DisplayNameAboveBlock
        {
            get
            {
                EventHandlerInfoAttribute info = GetType().GetCustomAttribute<EventHandlerInfoAttribute>();
                return info != null ?
                    info.EventHandlerName :
                    GetType().Name;
            }
        }

        #endregion
    }
}
