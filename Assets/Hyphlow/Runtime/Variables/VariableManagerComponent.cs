using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System;
using UnityObj = UnityEngine.Object;

#if UNITY_EDITOR
using UnityEditor;
#endif

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow
{
    [DisallowMultipleComponent]
    [ExecuteInEditMode]
    [MovedFrom(true, "AtMycelia.Hyphlow", 
        "AtMycelia.Amanita.Core")]
    /// <summary>
    /// A MonoBehaviour wrapper for the VariableManager class, which allows it to be 
    /// used as a component on a GameObject. This is useful for things such as 
    /// Flowcharts, which can delegate their variable-management to another module.
    /// </summary>
    public class VariableManagerComponent : MonoBehaviour, IVariableManager, IDisposable, IMuscariableSource
    {
        [SerializeField, HideInInspector] private UnityObj _unityObjOwner;
        [SerializeField, HideInInspector] private VariableManager _variableManager = new VariableManager();
        [SerializeField, HideInInspector] private Flowchart _cachedFlowchart;

        /// <summary>
        /// The owner of the variables in this manager. Note that this 
        /// property's setter will update said variables' Owner fields
        /// based on the value passed.
        /// </summary>
        public IVariableSource Owner
        {
            get
            {
                // A destroyed owner still passes the `is` check, so Unity's null check
                // comes first
                bool hasLiveOwner = _unityObjOwner != null;
                if (hasLiveOwner && _unityObjOwner is IVariableSource varSource)
                {
                    return varSource;
                }
                else
                {
                    return this;
                }
            }
            set
            {
                _unityObjOwner = value as UnityObj;
                _variableManager.VarOwner = value;
            }
        }
        public IReadOnlyList<IVariable> Variables => _variableManager.Variables;

        public string UniqueId => _variableManager.UniqueId;

        public string Name { get => _variableManager.Name; set => _variableManager.Name = value; }

        IReadOnlyList<Muscariable> IVariableSource<Muscariable>.Variables => ((IVariableSource<Muscariable>)_variableManager).Variables;

        public event Action<IVariable> VariableAdded
        {
            add
            {
                _variableManager.VariableAdded += value;
            }

            remove
            {
                _variableManager.VariableAdded -= value;
            }
        }

        public event Action<IVariable> VariableRemoved
        {
            add
            {
                _variableManager.VariableRemoved += value;
            }

            remove
            {
                _variableManager.VariableRemoved -= value;
            }
        }

        protected virtual void Awake()
        {
            EnsureOwner();
            _variableManager.Refresh();
        }

        protected virtual void EnsureOwner()
        {
            bool hasLiveOwner = _unityObjOwner != null; // Before the `is`, which destroyed ones pass
            if (hasLiveOwner && _unityObjOwner is IVariableSource knownOwner)
            {
                // The inner manager's owner isn't serialized, so after a load it's empty and
                // would default to the manager itself. Refreshing then stamps that on the
                // variables, which can't be saved as the owner of a reference to them.
                _variableManager.VarOwner = knownOwner;
                return;
            }

            if (_cachedFlowchart == null)
            {
                _cachedFlowchart = GetComponent<Flowchart>();
            }

            if (_cachedFlowchart == null)
            {
                Debug.LogWarning("VariableManagerComponent requires a Flowchart component to act as owner.");
                return;
            }

            Owner = _cachedFlowchart;
        }

        private void OnEnable()
        {
            EnsureOwner();
            #if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                QueueMigrationIfNeeded();
            }
            #endif

            _variableManager.OnEnable();
        }

        private void OnDisable()
        {
            _variableManager.OnDisable();
        }

        public void Refresh()
        {
            EnsureOwner();
            _variableManager.Refresh();
        }

#if UNITY_EDITOR
        private static bool _migrationQueued;

        private static bool ShouldSkipEditorWork()
        {
            return EditorApplication.isCompiling ||
                EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private void QueueMigrationIfNeeded()
        {
            if (_migrationQueued || ShouldSkipEditorWork())
            {
                return;
            }

            _migrationQueued = true;
            EditorApplication.delayCall += RunQueuedMigration;
        }

        private static void RunQueuedMigration()
        {
            _migrationQueued = false;

            if (ShouldSkipEditorWork())
            {
                return;
            }

            MigrateAllFlowchartVariables();
        }

        private static void MigrateAllFlowchartVariables()
        {
            Flowchart[] flowcharts = FindObjectsByType<Flowchart>(FindObjectsSortMode.None);
            int migratedCount = 0;
            string fcsMigratedFor = "";
            for (int i = 0; i < flowcharts.Length; i++)
            {
                Flowchart flowchart = flowcharts[i];
                if (flowchart == null)
                {
                    continue;
                }

                if (!flowchart.gameObject.scene.IsValid() || !flowchart.gameObject.scene.isLoaded)
                {
                    continue;
                }

                VariableManagerComponent component = flowchart.GetComponent<VariableManagerComponent>();
                if (component == null)
                {
                    component = Undo.AddComponent<VariableManagerComponent>(flowchart.gameObject);
                }

                bool success;
                component.MigrateFromFlowchart(out success);
                component.SetGlobalVarsToPublic();
                if (success)
                {
                    fcsMigratedFor += flowchart.name + ", ";
                    migratedCount++;
                }
            }

            if (migratedCount > 0)
            {
                string logMessage = $"VariableManagerComponent: Migrated variables " +
                    $"for {migratedCount} Flowchart(s): {fcsMigratedFor}";
                Debug.Log(logMessage);
            }
        }

        public void MigrateFromFlowchart(out bool success)
        {
            success = false;
            EnsureOwner();
            IList<Variable> legacyVarsToMigrate = GetComponents<Variable>();

            if (legacyVarsToMigrate.Count == 0)
            {
                Debug.Log("VariableManagerComponent: No Flowchart variables found to migrate.");
                return;
            }

            // In case they are already migrated
            for (int i = 0; i < legacyVarsToMigrate.Count; i++)
            {
                Variable legacyVar = legacyVarsToMigrate[i];
                _variableManager.RemoveVariable(legacyVar);
                // ^Since we expect the legacy stuff to get converted
            }
            _variableManager.MigrateLegacyVariables(legacyVarsToMigrate);

            ClearFcLocalVarLists();
            void ClearFcLocalVarLists()
            {
                // Doing it by reflection since we don't want to add more bloat to Flowchart
                // just for this migration, and we don't want to make the fields public either.
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var flowchartType = typeof(Flowchart);
                var legacyVariablesField = flowchartType.GetField("_legacyVariables", flags);
                if (legacyVariablesField != null)
                {
                    legacyVariablesField.SetValue(_cachedFlowchart, new List<Variable>());
                }

                var muscariablesField = flowchartType.GetField("_oldMuscariables", flags);
                if (muscariablesField != null)
                {
                    muscariablesField.SetValue(_cachedFlowchart, new List<Muscariable>());
                }
            }

            // We don't want the old variables hanging around anymore at this point;
            // otherwise, we might re-migrate them on the next editor update and end
            // up with duplicates. So let's just delete them.
            for (int i = 0; i < legacyVarsToMigrate.Count; i++)
            {
                Variable legacyVar = legacyVarsToMigrate[i];
                DestroyImmediate(legacyVar);
            }

            _variableManager.Refresh();
            Owner = _cachedFlowchart;

            EditorUtility.SetDirty(this);
            EditorUtility.SetDirty(_cachedFlowchart);
            success = true;
        }

        public IVariable AddVariable(IVariable toAdd)
        {
            return _variableManager.AddVariable(toAdd);
        }

        public void RemoveVariable(IVariable toRemove)
        {
            _variableManager.RemoveVariable(toRemove);
        }

        public IVariable GetVariable(byte itemId)
        {
            return _variableManager.GetVariable(itemId);
        }

        T IVariableSource.GetVariableOfType<T>()
        {
            return _variableManager.GetVariableOfType<T>();
        }

        public IVariable GetVariable(string name, StringComparison strCompare = StringComparison.Ordinal)
        {
            return _variableManager.GetVariable(name, strCompare);
        }

        T IVariableSource.GetVariableOfType<T>(string name, StringComparison strCompare)
        {
            return _variableManager.GetVariableOfType<T>(name, strCompare);
        }

        public IVariable GetVariableOfType(Type type, string name, StringComparison strCompare = StringComparison.Ordinal)
        {
            return _variableManager.GetVariableOfType(type, name, strCompare);
        }

        public bool Contains(IVariable var)
        {
            return _variableManager.Contains(var);
        }

        public void ReorderVariables(IList<IVariable> newlyOrderedVars)
        {
            _variableManager.ReorderVariables(newlyOrderedVars);
        }

        /// <summary>
        /// Value is default, scope is private. If you want to specify those, use the generic version of this method.
        /// </summary>
        public Muscariable AddNewVariableOfContentType(Type contentType, string key)
        {
            var result = _variableManager.AddNewVariableOfContentType(contentType, key);
            return result;
        }

        public Muscariable AddVariable(Muscariable toAdd)
        {
            return _variableManager.AddVariable(toAdd);
        }

        public void RemoveVariable(Muscariable toRemove)
        {
            _variableManager.RemoveVariable(toRemove);
        }

        public void Clear()
        {
            _variableManager.Clear();
        }

        public Muscariable<TContentType> AddNewVariableOfContentType<TContentType>(string key, TContentType defaultVal = default, 
            AccessScope scope = AccessScope.Private)
        {
            return (Muscariable<TContentType>)_variableManager.AddNewVariableOfContentType(key, defaultVal, scope);
        }

        protected virtual void OnValidate()
        {
            if (!Application.isPlaying)
            {
                EnsureOwner();
            }

#if UNITY_EDITOR
            if (ShouldSkipEditorWork())
            {
                return;
            }

            QueueMigrationIfNeeded();
            SetGlobalVarsToPublic();
#endif
        }

        void SetGlobalVarsToPublic()
        {
            // Since now the Global value in the enum is just there for backwards compat,
            // let's just convert any variables that are set to Global to Public, since 
            // the concept of Global vars is now limited to VSAs.
            var vManager = _variableManager;

            var globalVars = vManager.Variables.Where(VarIsGlobal).ToList();//
            for (int i = 0; i < globalVars.Count; i++)
            {
                var globalVar = globalVars[i];
                globalVar.Scope = AccessScope.Public;
            }
        }

        private bool VarIsGlobal(IVariable var)
        {
            if (var == null)
            {
                string errorMessage =
                    $"Found null var in manager on GameObject {this.name}. There might be an issue with " +
                    $"a Flowchart in the scene.";
                Debug.LogError(errorMessage);
                return false;
            }
            bool result = var.Scope == AccessScope.Global;
            return result;
        }
#endif

        public void Dispose()
        {
            _unityObjOwner = null;
            _cachedFlowchart = null;
            _variableManager.Dispose();
        }

        protected void OnDestroy()
        {
            Dispose();
        }

        public void ResetAllVars()
        {
            _variableManager.ResetAllVars();
        }

        Muscariable IMuscariableSource.AddNewVariableOfContentType<TContentType>(string k, TContentType defaultVal, AccessScope scope)
        {
            return ((IMuscariableSource)_variableManager).AddNewVariableOfContentType(k, defaultVal, scope);
        }
    }

}