using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Maintains a registry of all available variables from various sources accessible in the scene.
    /// </summary>
    public static class VariableRegistry
    {
#if UNITY_EDITOR
        [InitializeOnLoadMethod]
        private static void InitializeInEditor()
        {
            ResetSubs();
            InitializeDelayed();
        }
#endif

        /// <summary>
        /// Called by <see cref="HyphlowStartupModule"/>. Rebuilds right away, since Flowcharts
        /// may need the global variables as soon as they're instantiated.
        /// </summary>
        internal static void InitializeAtRuntime()
        {
            ResetSubs();
            Rebuild();
        }

        private static void ResetSubs()
        {
            SetSubs(false);
            SetSubs(true);
        }

        private static void SetSubs(bool on)
        {
            ToggleEditorSubs(on);
            ToggleRuntimeSubs(on);
        }

        private static void ToggleEditorSubs(bool on)
        {
#if UNITY_EDITOR
            if (on)
            {
                Selection.selectionChanged += OnSelectionChanged;
                AssemblyReloadEvents.afterAssemblyReload += InitializeDelayed;
                EditorSceneManager.sceneOpened += OnSceneOpened;
                EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
                PrefabStage.prefabStageOpened += OnPrefabStageChanged;
                PrefabStage.prefabStageClosing += OnPrefabStageChanged;
            }
            else
            {
                Selection.selectionChanged -= OnSelectionChanged;
                AssemblyReloadEvents.afterAssemblyReload -= InitializeDelayed;
                EditorSceneManager.sceneOpened -= OnSceneOpened;
                EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
                PrefabStage.prefabStageOpened -= OnPrefabStageChanged;
                PrefabStage.prefabStageClosing -= OnPrefabStageChanged;
            }
#endif
        }

#if UNITY_EDITOR
        // Which Flowcharts' variables can be picked depends on whether prefab mode is open
        private static void OnPrefabStageChanged(PrefabStage _)
        {
            RequestRebuild();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                Rebuild();
            }
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            Rebuild();
        }
#endif

        private static void OnSelectionChanged()
        {
#if UNITY_EDITOR
            var selected = Selection.activeGameObject;

            if (selected != null && selected.TryGetComponent<Flowchart>(out var fc))
            {
                Rebuild(fc);
            }
#endif
        }

        private static void InitializeDelayed()
        {
#if UNITY_EDITOR
            EditorApplication.delayCall += () =>
            {
                Rebuild();
            };
#else
            Rebuild(); // No delayCall in builds, but nothing to wait out either
#endif
        }

        private static void ToggleRuntimeSubs(bool on)
        {
            if (on)
            {
                FlowchartSignals.VariableAdded += OnVarAddedOrRemoved;
                FlowchartSignals.VariableRemoved += OnVarAddedOrRemoved;
                FlowchartRegistry.FullRefreshed += OnFcRegFullRefreshed;
                FlowchartSignals.FlowchartDestroyed += OnFlowchartDestroyed;
                VariableSignals.PostValueChange += OnVariableValueChanged;

                VarSetSignals.VsaEnabled += OnVsaChanged;
                VarSetSignals.VsaDisabled += OnVsaChanged;
                VarSetSignals.VariableAdded += OnAnyVariableChanged;
                VarSetSignals.VariableRemoved += OnAnyVariableChanged;
            }
            else
            {
                FlowchartSignals.VariableAdded -= OnVarAddedOrRemoved;
                FlowchartSignals.VariableRemoved -= OnVarAddedOrRemoved;
                FlowchartRegistry.FullRefreshed -= OnFcRegFullRefreshed;
                FlowchartSignals.FlowchartDestroyed -= OnFlowchartDestroyed;
                VariableSignals.PostValueChange -= OnVariableValueChanged;

                VarSetSignals.VsaEnabled -= OnVsaChanged;
                VarSetSignals.VsaDisabled -= OnVsaChanged;
                VarSetSignals.VariableAdded -= OnAnyVariableChanged;
                VarSetSignals.VariableRemoved -= OnAnyVariableChanged;
            }
        }

        private static void OnVsaChanged(VariableSet asset)
        {
            RequestRebuild();
        }

        private static void OnAnyVariableChanged(VariableSet _, IVariable _2)
        {
            RequestRebuild();
        }

        /// <summary>
        /// For the VarSetSignals, which can come in bursts (a set with many variables
        /// getting edited, or many sets loading), so in the editor they share one rebuild.
        /// </summary>
        private static void RequestRebuild()
        {
#if UNITY_EDITOR
            if (_rebuildQueued)
            {
                return;
            }

            _rebuildQueued = true;
            EditorApplication.delayCall += () =>
            {
                _rebuildQueued = false;
                Rebuild();
            };
#else
            Rebuild();
#endif
        }

#if UNITY_EDITOR
        private static bool _rebuildQueued;
#endif

        private static void OnVariableValueChanged(IVariable variable, object arg2)
        {
            if (!Application.isPlaying)
            {
#if UNITY_EDITOR
                EditorApplication.delayCall += () =>
                {
                    if (variable == null)
                    {
                        return;
                    }
                    if (Application.isPlaying)
                    {
                        return; // We only want to respond to var value changes in the editor,
                                // since that's the only time we care about keeping the registry's
                                // values up to date with the actual variable values in the scene.
                    }
                    OnSelectionChanged();
                };
#endif
            }
            else
            {
                Rebuild();
            }
        }


        private static void OnFlowchartDestroyed(Flowchart flowchart)
        {
            Rebuild();
        }

        private static void OnFcRegFullRefreshed()
        {
            Rebuild();
        }

        private static void OnVarAddedOrRemoved(Flowchart flowchart, IVariable _)
        {
            Rebuild(flowchart);
        }

        public static void Rebuild(IVariableSource localSource = null)
        {
            // Finding the sets loads them, and a set's OnEnable raises VsaEnabled, which
            // would land us back here mid-rebuild. So those requests wait for this one.
            if (_isRebuilding)
            {
                _rebuildPending = true;
                return;
            }

            _isRebuilding = true;
            try
            {
                RebuildNow(localSource);
            }
            finally
            {
                _isRebuilding = false;
            }

            if (_rebuildPending)
            {
                // The sets are all loaded by now, so this won't come back around again
                _rebuildPending = false;
                Rebuild(localSource);
            }
        }

        private static bool _isRebuilding, _rebuildPending;

        /// <summary>
        /// For variable dropdowns, before reading the registry. Rebuilds that happen on their own
        /// (recompiles, leaving play mode...) have no local source, which leaves out private
        /// variables, so this rebuilds for the Flowchart of whatever's being edited if needed.
        /// </summary>
        public static void EnsureBuiltFor(UnityEngine.Object edited)
        {
            Component component = edited as Component;
            if (component != null && component.TryGetComponent(out Flowchart flowchart) &&
                !ReferenceEquals(_localSource, flowchart))
            {
                Rebuild(flowchart);
            }
        }

        private static IVariableSource _localSource;

        private static void RebuildNow(IVariableSource localSource)
        {
            _localSource = localSource;
            RefreshSources();
            _registeredVars.Clear();
            _varsByType.Clear();

            RegisterLocalVars();
            void RegisterLocalVars()
            {
                if (localSource != null)
                {
                    IReadOnlyList<IVariable> localVars = localSource.Variables;
                    for (int i = 0; i < localVars.Count; i++)
                    {
                        IVariable toRegister = localVars[i];
                        string key = string.Format(_localSourceKeyFormat,
                            localSource.Name, toRegister.Key);
                        Register(key, toRegister);
                        StampOwner(toRegister, localSource);
                    }
                }
            }

            RegisterOtherNonGlobalSourceVars();
            void RegisterOtherNonGlobalSourceVars()
            {
                // At least for now, these will only be flowcharts. Why? Those are the
                // only other variable sources that we expect to exist in a scene.
                IReadOnlyList<Flowchart> otherFcs = FindFlowchartsToGoThrough();
                IReadOnlyList<Flowchart> FindFlowchartsToGoThrough()
                {
                    // Only the ones the source being edited could actually refer to; see
                    // FlowchartRegistry.GetFlowchartsReachableFrom
                    IReadOnlyList<Flowchart> cachedFcs = FlowchartRegistry.GetFlowchartsReachableFrom(
                        localSource as UnityEngine.Object);
                    List<Flowchart> toGoThrough = new List<Flowchart>(cachedFcs.Count);

                    for (int i = 0; i < cachedFcs.Count; i++)
                    {
                        var fc = cachedFcs[i];
                        bool shouldConsider = fc != null && !ReferenceEquals(fc, localSource);
                        if (shouldConsider)
                        {
                            toGoThrough.Add(fc);
                        }
                    }

                    return toGoThrough;
                }

                for (int i = 0; i < otherFcs.Count; i++)
                {
                    Flowchart otherElem = otherFcs[i];
                    IReadOnlyList<IVariable> otherVars = otherElem.Variables;
                    for (int j = 0; j < otherVars.Count; j++)
                    {
                        IVariable toRegister = otherVars[j];
                        if (!AccessScopeDefaults.IsVisibleToOutsiders(toRegister.Scope))
                        {
                            continue;
                        }

                        // To make it clear to users these variables are _not_ local to the
                        // source they're editing from, we prefix said vars with their owners'
                        // names based on a specific format.
                        string key = string.Format(_nonLocalFlowchartKeyFormat,
                            otherElem.gameObject.name, toRegister.Key);
                        Register(key, toRegister);
                        StampOwner(toRegister, otherElem);
                    }
                }
            }

            RegisterGlobals();
            void RegisterGlobals()
            {
                for (int i = 0; i < _registeredSources.Count; i++)
                {
                    VariableSet source = _registeredSources[i];
                    if (!source.IncludeInRegistry)
                    {
                        continue;
                    }

                    IReadOnlyList<IVariable> sourceVariables = source.Variables;
                    for (int j = 0; j < sourceVariables.Count; j++)
                    {
                        IVariable toRegister = sourceVariables[j];
                        string key = string.Format(_globalSourceKeyFormat, source.name, toRegister.Key);
                        Register(key, toRegister);
                        StampOwner(toRegister, source);
                    }
                }
            }

            RegistryChanged?.Invoke();
        }

        /// <summary>
        /// Owners aren't serialized, and the cached one can be missing or wrong (for example
        /// after a load). The registry knows which source each variable came from, so it
        /// makes sure the variable agrees. Otherwise, something that saves a reference to
        /// the variable (like a variable data field) would record it without an owner.
        /// </summary>
        private static void StampOwner(IVariable variable, IVariableSource source)
        {
            bool isLegacyVariable = variable is Variable;
            // Legacy variables always belong to the Flowchart they're on, and refuse setting it
            if (isLegacyVariable || ReferenceEquals(variable.Owner, source))
            {
                return;
            }

            variable.Owner = source;
        }


        private static void RefreshSources()
        {
            _registeredSources.Clear();
            IReadOnlyList<VariableSet> candidates = FindCandidateSources();
            for (int i = 0; i < candidates.Count; i++)
            {
                VariableSet candidate = candidates[i];
                bool shouldRegister = candidate != null && candidate.IncludeInRegistry &&
                    !candidate.IsDetached;
                if (shouldRegister)
                {
                    _registeredSources.Add(candidate);
                }
            }
        }

        private static IReadOnlyList<VariableSet> FindCandidateSources()
        {
#if UNITY_EDITOR
            // Every set in the project, loaded or not
            string[] guids = AssetDatabase.FindAssets($"t:{nameof(VariableSet)}");
            var result = new List<VariableSet>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                result.Add(AssetDatabase.LoadAssetAtPath<VariableSet>(path));
            }

            return result;
#else
            // Builds can only see the sets in Resources folders (which is part of why the
            // Control Panel keeps them in one), plus whichever ones loaded scenes reference.
            EnsureResourcesSetsLoaded();
            return Resources.FindObjectsOfTypeAll<VariableSet>();
#endif
        }

#if !UNITY_EDITOR
        private static void EnsureResourcesSetsLoaded()
        {
            if (_resourcesSets == null)
            {
                _resourcesSets = Resources.LoadAll<VariableSet>(string.Empty);
            }
        }

        // Held onto so that unloading unused assets can't take them away between rebuilds
        private static VariableSet[] _resourcesSets;
#endif

        // This should exclude the VSAs that have their IncludeInRegistry property set to false,
        // since those are meant to be ignored by this class.
        private static readonly List<VariableSet> _registeredSources 
            = new List<VariableSet>();

        public static IReadOnlyList<VariableSet> RegisteredSources => _registeredSources;

        // Master dictionary of all variables
        private static readonly Dictionary<string, IVariable> _registeredVars = 
            new Dictionary<string, IVariable>();

        // Secondary index: contentType -> dict of vars
        private static readonly Dictionary<Type, Dictionary<string, IVariable>> _varsByType =
            new Dictionary<Type, Dictionary<string, IVariable>>();

        public static IReadOnlyDictionary<string, IVariable> Variables => _registeredVars;
        public static event Action RegistryChanged = delegate { };

        /// <summary>
        /// Registers the given variable under the given key, and also adds it to the secondary index for its content type.
        /// </summary>
        private static void Register(string key, IVariable toRegister)
        {
            // The key we want to register the var under won't necessarily be the same as the
            // var's own key, since we might want to prefix or postfix it with something.
            _registeredVars[key] = toRegister;
            
            var type = toRegister.ContentType;
            var dictForContentType = EnsureDictForContentType(type);
            dictForContentType[key] = toRegister;
        }

        private static Dictionary<string, IVariable> EnsureDictForContentType(Type contentType)
        {
            _varsByType.TryGetValue(contentType, out var dictForContentType);
            bool weHaveDictForContentType = dictForContentType != null;
            if (!weHaveDictForContentType)
            {
                dictForContentType = new Dictionary<string, IVariable>();
                _varsByType[contentType] = dictForContentType;
            }
            return dictForContentType;
        }

        private static readonly string _localSourceKeyFormat = "This/{1}";
        // ^This should usually make the local Fc's name show up at the top of the
        // var-selection popup
        private static readonly string _nonLocalFlowchartKeyFormat = "[Others in Scene]/[{0}]/{1}";
        private static readonly string _globalSourceKeyFormat = "~Globals~/~{0}~/{1}";

        /// <summary>
        /// Returns available variables matching the given content type. If getAllAssignableTypes 
        /// is true, it also returns variables whose content types are assignable to the given 
        /// content type (e.g. if contentType is Component, it also returns variables of type 
        /// SpriteRenderer since SpriteRenderer is a Component).
        /// </summary>
        public static IReadOnlyDictionary<string, IVariable> GetVarsOfType(Type contentType = null, 
            bool getAllAssignableTypes = false)
        {
            IReadOnlyDictionary<string, IVariable> result;
            bool giveThemEverything = contentType == null;
            if (giveThemEverything)
            {
                result = _registeredVars;
            }
            else
            {
                if (getAllAssignableTypes)
                {
                    var merged = new Dictionary<string, IVariable>();
                    foreach (var kvp in _varsByType)
                    {
                        var type = kvp.Key;
                        bool compatible = TypeUtils.TypesCompatible(contentType, type);
                        if (compatible)
                        {
                            foreach (var kvp2 in kvp.Value)
                            {
                                merged[kvp2.Key] = kvp2.Value;
                            }
                        }
                    }
                    result = merged;
                }
                else if (_varsByType.TryGetValue(contentType, out var dict))
                {
                    // This way, we don't make a whole new dictionary if we don't have to
                    result = dict;
                }
                else
                {
                    result = _emptyDict;
                }

            }
            return result;
        }

        /// <summary>
        /// Returns available variables matching any of the given content types.
        /// If null/empty, returns all.
        /// </summary>
        public static IReadOnlyDictionary<string, IVariable> GetVarsOfMultiTypes(
            IList<Type> contentTypes = null, 
            bool getAllAssignableTypes = false)
        {
            IReadOnlyDictionary<string, IVariable> result;
            bool giveThemEverything = contentTypes == null || contentTypes.Count == 0;
            if (giveThemEverything)
            {
                result = _registeredVars;
            }
            else if (contentTypes.Count == 1)
            {
                return GetVarsOfType(contentTypes[0], getAllAssignableTypes);
            }
            else
            {
                var merged = new Dictionary<string, IVariable>();
                if (getAllAssignableTypes)
                {
                    foreach (var kvp in _varsByType)
                    {
                        var type = kvp.Key;
                        bool compatible = false;
                        for (int i = 0; i < contentTypes.Count; i++)
                        {
                            if (TypeUtils.TypesCompatible(contentTypes[i], type))
                            {
                                compatible = true;
                                break;
                            }
                        }

                        if (compatible)
                        {
                            foreach (var kvp2 in kvp.Value)
                            {
                                merged[kvp2.Key] = kvp2.Value;
                            }
                        }
                    }
                }
                else
                {
                    for (int i = 0; i < contentTypes.Count; i++)
                    {
                        var type = contentTypes[i];
                        if (_varsByType.TryGetValue(type, out var dict))
                        {
                            foreach (var kvp in dict)
                            {
                                merged[kvp.Key] = kvp.Value;
                            }
                        }
                    }
                }

                result = merged;

            }
            return result;
        }

        private static readonly IReadOnlyList<VariableSet> _emptySources = new List<VariableSet>();
        private static readonly ReadOnlyDictionary<string, IVariable> _emptyDict =
            new ReadOnlyDictionary<string, IVariable>(new Dictionary<string, IVariable>());
    }
}