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
        private static bool ShouldSkipEditorWork()
        {
            return EditorApplication.isCompiling ||
                EditorApplication.isUpdating ||
                EditorApplication.isPlayingOrWillChangePlaymode;
        }
#endif

        public IVariable AddVariable(IVariable toAdd)
        {
            return _variableManager.AddVariable(toAdd);
        }

        /// <summary>
        /// See <see cref="VariableManager.Insert"/>.
        /// </summary>
        /// <inheritdoc cref="VariableManager.ReserveId"/>
        internal byte ReserveId(ICollection<byte> alsoTaken)
        {
            byte result = _variableManager.ReserveId(alsoTaken);
#if UNITY_EDITOR
            // The counter that moved is saved here
            UnityEditor.EditorUtility.SetDirty(this);
#endif
            return result;
        }

        public Muscariable Insert(int index, IVariable toAdd)
        {
            return _variableManager.Insert(index, toAdd);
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

        public void Dispose()
        {
            _unityObjOwner = null;
            _cachedFlowchart = null;
            _variableManager.Dispose();
        }

        protected void OnDestroy()
        {
            // Not Dispose: being destroyed isn't the same as having all variables deleted.
            // Removing them would tell every listener (the Flowchart window among them) that
            // each one was deleted, whenever a scene closes or Play Mode ends.
            _variableManager.StopNotifying();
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