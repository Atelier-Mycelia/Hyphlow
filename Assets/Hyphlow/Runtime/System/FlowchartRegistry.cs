using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityObj = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Centralized registry that keeps Flowcharts discoverable in both the editor and at runtime.
    /// </summary>
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public static class FlowchartRegistry
    {
        private static readonly bool _readAssetFlowchartsInRuntime = false;
        // ^ False by default so that the game won't be slowed down by searching for
        // asset Fcs as soon as the game loads.
        private static readonly bool _readAssetFlowchartsInEditor = true;

        static FlowchartRegistry()
        {
            EnsureInitialized();
        }

#if UNITY_EDITOR
        [InitializeOnLoadMethod()]
        private static void OnEditorLoad()
        {
            Debug.Log("FlowchartRegistry initializing on editor load.");
            EnsureInitialized(true);//
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] 
        private static void OnRuntimeLoad()
        {
            // Note: RuntimeInitializeLoadType.BeforeSceneLoad makes this execute once per app launch,
            // right before the first scene is loaded. Not right before just any scene is loaded.
            EnsureInitialized(true);
        }

        public static void EnsureInitialized(bool forceReinitialize = false)
        {
            if (_isInitialized && !forceReinitialize)
            {
                return;
            }

            SetSubs(false);
            SetSubs(true);
            CaptureExistingFlowcharts();
            _isInitialized = true;
        }

        private static bool _isInitialized;

        private static void SetSubs(bool on)
        {
            if (on)
            {
                FlowchartSignals.FlowchartEnabled += OnFlowchartEnabled;
                FlowchartSignals.FlowchartDestroyed += OnFlowchartDestroyed;
                SceneManager.sceneLoaded += OnSceneLoaded;
            }
            else
            {
                FlowchartSignals.FlowchartEnabled -= OnFlowchartEnabled;
                FlowchartSignals.FlowchartDestroyed -= OnFlowchartDestroyed;
                SceneManager.sceneLoaded -= OnSceneLoaded;
            }

            ToggleEditorSubs(on);
        }

        private static void OnSceneLoaded(Scene arg0, LoadSceneMode arg1)
        {
            CaptureExistingFlowcharts();
        }

        private static void OnFlowchartEnabled(Flowchart flowchart)
        {
            if (IsPrefabModeFlowchart(flowchart))
            {
                RegisterFlowchart(flowchart, _prefabModeFlowcharts);
                return;
            }

            if (IsSceneFlowchart(flowchart))
            {
                RegisterFlowchart(flowchart, _sceneFlowcharts);
                return;
            }

            if (IsAssetFlowchart(flowchart))
            {
                RegisterFlowchart(flowchart, _assetFlowcharts);
            }
        }

        private static void OnFlowchartDestroyed(Flowchart flowchart)
        {
            UnregisterFlowchart(flowchart);
        }

        private static void CaptureExistingFlowcharts()
        {
            _flowchartLookup.Clear();
            _sceneFlowcharts.Clear();
            _assetFlowcharts.Clear();
            _prefabModeFlowcharts.Clear();

            CaptureLoadedFlowcharts();
            CaptureResourceFlowcharts();
            FullRefreshed();
        }

        public static event Action FullRefreshed = delegate { };

        private static void CaptureLoadedFlowcharts()
        {
            CaptureEditorFlowcharts();
            if (!Application.isPlaying)
            {
                return;
            }

            CaptureSceneFlowcharts();
        }

        private static void CaptureEditorFlowcharts()
        {
#if UNITY_EDITOR
            Flowchart[] found = Resources.FindObjectsOfTypeAll<Flowchart>();
            for (int i = 0; i < found.Length; i++)
            {
                Flowchart flowchart = found[i];
                if (IsPrefabModeFlowchart(flowchart))
                {
                    RegisterFlowchart(flowchart, _prefabModeFlowcharts);
                    continue;
                }

                if (IsSceneFlowchart(flowchart))
                {
                    RegisterFlowchart(flowchart, _sceneFlowcharts);
                }
            }
#endif
        }

        private static void CaptureSceneFlowcharts()
        {
            Flowchart[] flowcharts = UnityObj.FindObjectsByType<Flowchart>(FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            for (int i = 0; i < flowcharts.Length; i++)
            {
                RegisterFlowchart(flowcharts[i], _sceneFlowcharts);
            }
        }

        private static void CaptureResourceFlowcharts()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying && _readAssetFlowchartsInEditor)
            {
                CaptureResourceFlowchartsInEditor();
                return;
            }
#endif
            if (Application.isPlaying && _readAssetFlowchartsInRuntime)
            {
                CaptureResourceFlowchartsAtRuntime();
            }
        }

#if UNITY_EDITOR
        private static void CaptureResourceFlowchartsInEditor()
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                if (!IsResourcePath(path))
                {
                    continue;
                }

                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    continue;
                }

                RegisterFlowchartsInPrefab(prefab);
            }
        }
#endif

        private static void CaptureResourceFlowchartsAtRuntime()
        {
            GameObject[] prefabs = Resources.LoadAll<GameObject>(string.Empty);
            // ^Note that Resources.LoadAll returns only the top-level assets,
            // so we have to iterate through them and find any nested Flowcharts.
            for (int i = 0; i < prefabs.Length; i++)
            {
                GameObject prefab = prefabs[i];
                if (prefab == null)
                {
                    continue;
                }

                RegisterFlowchartsInPrefab(prefab);
            }
        }

        private static void RegisterFlowchartsInPrefab(GameObject prefab)
        {
            Flowchart[] flowcharts = prefab.GetComponentsInChildren<Flowchart>(true);
            for (int i = 0; i < flowcharts.Length; i++)
            {
                RegisterFlowchart(flowcharts[i], _assetFlowcharts);
            }
        }

        private static void RegisterFlowchart(Flowchart flowchart, IDictionary<string, Flowchart> lookup)
        {
            if (flowchart == null || string.IsNullOrEmpty(flowchart.UniqueId))
            {
                return;
            }

            string uid = flowchart.UniqueId;
            lock (_syncLock)
            {
                lookup[uid] = flowchart;
                RefreshLookupEntry(uid);
            }
        }

        private static void UnregisterFlowchart(Flowchart flowchart)
        {
            if (flowchart == null || string.IsNullOrEmpty(flowchart.UniqueId))
            {
                return;
            }

            string uid = flowchart.UniqueId;
            lock (_syncLock)
            {
                //Debug.Log($"Unregistering Flowchart {flowchart.name} from registry");
                // A prefab instance shares its asset's id, so only remove the entries that
                // are this exact Flowchart. Otherwise, closing prefab mode (for example)
                // would also unregister the matching scene and asset Flowcharts.
                RemoveIfRegisteredAs(_sceneFlowcharts, uid, flowchart);
                RemoveIfRegisteredAs(_assetFlowcharts, uid, flowchart);
                RemoveIfRegisteredAs(_prefabModeFlowcharts, uid, flowchart);
                RefreshLookupEntry(uid);
            }
        }

        private static void RemoveIfRegisteredAs(IDictionary<string, Flowchart> lookup, string uid,
            Flowchart flowchart)
        {
            bool found = lookup.TryGetValue(uid, out Flowchart registered);
            if (found && ReferenceEquals(registered, flowchart))
            {
                lookup.Remove(uid);
            }
        }

        /// <summary>
        /// Points the main lookup's entry for the uid at the Flowchart that should represent
        /// it. A prefab instance shares its asset's id, so without this, whichever registered
        /// last would win; that used to let prefab assets hide their scene instances.
        /// </summary>
        private static void RefreshLookupEntry(string uid)
        {
            Flowchart preferred = FindPreferredFlowchart(uid);
            if (preferred == null)
            {
                _flowchartLookup.Remove(uid);
            }
            else
            {
                _flowchartLookup[uid] = preferred;
            }
        }

        /// <summary>
        /// Prefab-mode Flowcharts come first since they're what's being edited when prefab
        /// mode is open, then scene Flowcharts, then asset ones.
        /// </summary>
        private static Flowchart FindPreferredFlowchart(string uid)
        {
            if (TryGetLive(_prefabModeFlowcharts, uid, out Flowchart result))
            {
                return result;
            }

            if (TryGetLive(_sceneFlowcharts, uid, out result))
            {
                return result;
            }

            TryGetLive(_assetFlowcharts, uid, out result);
            return result;
        }

        private static bool TryGetLive(IDictionary<string, Flowchart> lookup, string uid,
            out Flowchart flowchart)
        {
            lookup.TryGetValue(uid, out flowchart);
            bool isLive = flowchart != null; // Unity's null check, to skip destroyed ones
            return isLive;
        }

        /// <summary>
        /// Rebuilds the registry from scratch. Call this after changing a Flowchart's
        /// UniqueId, since the registry is keyed by it.
        /// </summary>
        public static void Recapture()
        {
            CaptureExistingFlowcharts();
        }

        private static bool IsSceneFlowchart(Flowchart flowchart)
        {
            if (flowchart == null || flowchart.gameObject == null)
            {
                return false;
            }

            var scene = flowchart.gameObject.scene;
            return scene.IsValid() && scene.isLoaded && !IsPrefabModeFlowchart(flowchart);
        }

        private static bool IsAssetFlowchart(Flowchart flowchart)
        {
            // Don't worry about what this will do in runtime. On init, this class
            // gathers up all the FCs under Resources folders and registers them
            // as asset flowcharts. During gameplay, we won't be loading any new ones,
            // so we won't be missing any asset flowcharts by relying on this method 
            // in response to OnEnable.
#if UNITY_EDITOR
            return flowchart != null && EditorUtility.IsPersistent(flowchart);
#else
            return false;
#endif
        }

        private static bool IsPrefabModeFlowchart(Flowchart flowchart)
        {
#if UNITY_EDITOR
            if (flowchart == null || flowchart.gameObject == null)
            {
                return false;
            }

            return PrefabStageUtility.GetPrefabStage(flowchart.gameObject) != null;
#else
            return false;
#endif
        }

        private static bool IsResourcePath(string assetPath)
        {
            return assetPath.IndexOf(_ResourcesFolderToken, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static readonly string _ResourcesFolderToken = "/Resources/";
        private static readonly object _syncLock = new object();

        // Keyed by unique id, which is generated on the Flowchart component and remains
        // consistent across scene loads and prefab instances.
        private static readonly Dictionary<string, Flowchart> _flowchartLookup =
            new Dictionary<string, Flowchart>(StringComparer.Ordinal);

        private static readonly Dictionary<string, Flowchart> _sceneFlowcharts =
            new Dictionary<string, Flowchart>(StringComparer.Ordinal);

        private static readonly Dictionary<string, Flowchart> _assetFlowcharts =
            new Dictionary<string, Flowchart>(StringComparer.Ordinal);

        private static readonly Dictionary<string, Flowchart> _prefabModeFlowcharts =
            new Dictionary<string, Flowchart>(StringComparer.Ordinal);

        /// <summary>
        /// Every Flowchart the registry knows of: prefab mode, scene and prefab asset ones
        /// together. Anything that lets the user pick a Block or variable should use
        /// <see cref="GetFlowchartsReachableFrom"/> instead, since not all of these can be
        /// referenced from wherever the user is editing.
        /// </summary>
        public static IReadOnlyList<Flowchart> GetFlowcharts()
        {
            lock (_syncLock)
            {
                return _flowchartLookup.Values.ToList();
            }
        }

        /// <summary>
        /// The Flowcharts that something on the given object may refer to. In prefab mode,
        /// that's the Flowcharts in the same prefab mode hierarchy. For a prefab asset
        /// that isn't open in prefab mode, it's the ones in that same asset. Otherwise, it's
        /// the ones in the loaded scenes. A Flowchart anywhere else (a different prefab
        /// asset, say) is left out: a reference to it would point at the asset itself instead
        /// of anything that's live. A null context counts as whatever is being edited in
        /// prefab mode, or else the scenes.
        /// </summary>
        public static IReadOnlyList<Flowchart> GetFlowchartsReachableFrom(UnityObj context)
        {
#if UNITY_EDITOR
            GameObject contextObject = FindGameObjectOf(context);
            PrefabStage stage = contextObject != null ?
                PrefabStageUtility.GetPrefabStage(contextObject) :
                PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null)
            {
                return FindPrefabModeFlowchartsIn(stage);
            }

            bool isPrefabAsset = contextObject != null && EditorUtility.IsPersistent(contextObject);
            if (isPrefabAsset)
            {
                return FindAssetFlowchartsInSameAssetAs(contextObject);
            }
#endif
            return GetSceneFlowcharts();
        }

        private static GameObject FindGameObjectOf(UnityObj context)
        {
            if (context is GameObject gameObject && gameObject != null)
            {
                return gameObject;
            }

            if (context is Component component && component != null)
            {
                return component.gameObject;
            }

            return null;
        }

#if UNITY_EDITOR
        private static IReadOnlyList<Flowchart> FindPrefabModeFlowchartsIn(PrefabStage stage)
        {
            IReadOnlyList<Flowchart> inPrefabMode = GetPrefabModeFlowcharts();
            var result = new List<Flowchart>(inPrefabMode.Count);
            for (int i = 0; i < inPrefabMode.Count; i++)
            {
                Flowchart flowchart = inPrefabMode[i];
                if (flowchart == null)
                {
                    continue;
                }

                GameObject flowchartObject = flowchart.gameObject;
                if (PrefabStageUtility.GetPrefabStage(flowchartObject) == stage)
                {
                    result.Add(flowchart);
                }
            }

            return result;
        }

        private static IReadOnlyList<Flowchart> FindAssetFlowchartsInSameAssetAs(GameObject contextObject)
        {
            Transform contextTransform = contextObject.transform;
            Transform contextRoot = contextTransform.root;

            IReadOnlyList<Flowchart> inAssets = GetAssetFlowcharts();
            var result = new List<Flowchart>(inAssets.Count);
            for (int i = 0; i < inAssets.Count; i++)
            {
                Flowchart flowchart = inAssets[i];
                if (flowchart == null)
                {
                    continue;
                }

                Transform flowchartTransform = flowchart.transform;
                if (flowchartTransform.root == contextRoot)
                {
                    result.Add(flowchart);
                }
            }

            return result;
        }
#endif

        public static IReadOnlyList<Flowchart> GetSceneFlowcharts()
        {
            lock (_syncLock)
            {
                return _sceneFlowcharts.Values.ToList();
            }
        }

        public static IReadOnlyList<Flowchart> GetAssetFlowcharts()
        {
            lock (_syncLock)
            {
                return _assetFlowcharts.Values.ToList();
            }
        }

        public static IReadOnlyList<Flowchart> GetPrefabModeFlowcharts()
        {
            lock (_syncLock)
            {
                return _prefabModeFlowcharts.Values.ToList();
            }
        }

        public static Flowchart GetFChartWith(string guid)
        {
            if (string.IsNullOrEmpty(guid))
            {
                return null;
            }

            lock (_syncLock)
            {
                _flowchartLookup.TryGetValue(guid, out Flowchart flowchart);
                return flowchart;
            }
        }

        public static void Clear()
        {
            lock (_syncLock)
            {
                _flowchartLookup.Clear();
                _sceneFlowcharts.Clear();
                _assetFlowcharts.Clear();
                _prefabModeFlowcharts.Clear();
            }
        }

        private static void ToggleEditorSubs(bool on)
        {
#if UNITY_EDITOR
        if (on)
        {
            EditorSceneManager.sceneOpened += OnEditorSceneOpened;
            EditorSceneManager.sceneClosed += OnEditorSceneClosed;
            AssemblyReloadEvents.afterAssemblyReload += OnAfterAssemblyReload;
        }
        else
        {
            EditorSceneManager.sceneOpened -= OnEditorSceneOpened;
            EditorSceneManager.sceneClosed -= OnEditorSceneClosed;
            AssemblyReloadEvents.afterAssemblyReload -= OnAfterAssemblyReload;
        }
#endif
        }

        private static void OnEditorSceneClosed(Scene scene)
        {
        #if UNITY_EDITOR
            EditorApplication.delayCall += CaptureExistingFlowcharts;
        #endif
        }

        private static void OnEditorSceneOpened(Scene scene, OpenSceneMode mode)
        {
        #if UNITY_EDITOR
            EditorApplication.delayCall += CaptureExistingFlowcharts;
        #endif
        }

#if UNITY_EDITOR
        private static void OnAfterAssemblyReload()
        {
            // Rebind callbacks and do a full recapture after domain reload.
            EnsureInitialized(true);
        }
#endif
    }
}