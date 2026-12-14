using AtMycelia.Collections;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityObj = UnityEngine.Object;
using UnityEngine.Serialization;
using LegacyVariable = AtMycelia.Hyphlow.Variable;
#if UNITY_EDITOR
using UnityEditor;
#endif

using UnityEngine.Scripting.APIUpdating;

namespace AtMycelia.Hyphlow
{
    public interface IVariableManager : IReorderableVariableSource, IDisposable
    {
        /// <summary>
        /// Sets the values of all the vars this is managing back 
        /// to their initial values, as if they were just created.
        /// </summary>
        void ResetAllVars();
    }

    /// <summary>
    /// This class is responsible for the maintenance and upkeep of a collection of variables.
    /// It provides functionality to add, remove, retrieve, and reorder variables, as well as to ensure
    /// that each variable has a unique and valid ID. The manager also handles initialization and
    /// cleanup of variables, and it can notify listeners when variables are added or removed.
    /// </summary>
    [Serializable]
    [MovedFrom(true, sourceNamespace: "Fungus", sourceAssembly: "Fungus")]
    public sealed class VariableManager : IVariableManager, IMuscariableSource,
        IReorderableMuscariableSource
    {
        // Note: Unity does not serialize readonly fields, even if they're plain 
        // old Lists of types it otherwise serializes just fine. So, we have
        // to make these non-readonly and just be careful not to reassign them.
        [FormerlySerializedAs("muscariables")]
        [SerializeReference] private List<Muscariable> _muscariables = new();
        [FormerlySerializedAs("legacyVariables")]
        [SerializeField] private List<Variable> _legacyVariables = new();
        [FormerlySerializedAs("nextValidVarID")]
        [SerializeField] private byte _nextValidVarID = 1;
        [FormerlySerializedAs("isInitted")]
        [SerializeField] private bool _isInitted = false;

        public void Initialize()
        {
            if (IsInitted)
            {
                Debug.LogWarning($"VariableManager for {Name} is already initialized. " +
                    $"Reinitializing will clear all variables and reset the manager. " +
                    $"Proceeding with reinitialization.");
            }
            Clear();
            // Unlike a plain Clear, this starts the manager over
            _nextValidVarID = 1;
            IsInitted = true;
        }

        public bool IsInitted
        {
            get => _isInitted;
            private set => _isInitted = value;
        }

        /// <summary>
        /// Removes all variables from this manager. Note that this will fire the 
        /// appropriate events for each variable removed, so if you have any listeners
        /// for those events, they will be notified of each individual removal. 
        /// <br></br> <br></br>
        /// If you just want to clear the variables without 
        /// firing events, you can clear the _legacyVariables and _muscariables lists 
        /// directly and then call Refresh() to update the lookup and ensure valid IDs, 
        /// but be aware that doing so will not send any signals about the variables 
        /// being removed. That could lead to issues if you have other parts of your 
        /// code that rely on those signals.
        /// <br></br> <br></br>
        /// The counter for the next ID is left alone, so that the IDs of removed
        /// variables aren't handed out again. Why? Anything still pointing at one 
        /// would end up bound to an unrelated variable. It only starts over when
        /// it gets close to the highest value a byte can hold.
        /// </summary>
        public void Clear(bool triggerSignals = true)
        {
            // Remove them one by one so the right events fire
            while (_legacyVariables.Count > 0)
            {
                RemoveLegacyVarAtIndex(0, triggerSignals);
            }

            while (_muscariables.Count > 0)
            {
                RemoveMuscariAtIndex(0, triggerSignals);
            }
        }

        public IVariable RemoveLegacyVarAtIndex(int index, bool triggerSignals = true)
        {
            if (index < 0 || index >= _legacyVariables.Count)
            {
                string errorMessage = $"Index {index} is out of range for legacy variables. Valid range is " +
                    $"0 to {_legacyVariables.Count - 1}. No variable removed.";

                throw new IndexOutOfRangeException(errorMessage);
            }

            Variable toRemove = _legacyVariables[index];
            RemoveFromCaches(toRemove, triggerSignals);
            
            return toRemove;
        }

        private void RemoveFromCaches(IVariable toRemove, bool triggerSignals = true)
        {
            if (triggerSignals)
            {
                PreVariableRemoved(toRemove);
            }
            _legacyVariables.RemoveByReference(toRemove as Variable);
            _muscariables.RemoveByReference(toRemove as Muscariable);

            _lookup.Remove(toRemove.ItemId);
            MarkOwnerAsDirty();
            if (triggerSignals)
            {
                VariableRemoved(toRemove);
                if (!OwnerIsDetached)
                {
                    VariableSignals.VariableRemoved(toRemove);
                }
            }
        }

        // Detached VariableSet copies are meant to go unnoticed outside of themselves
        private bool OwnerIsDetached => VarOwner is VariableSet set && set.IsDetached;

        private Dictionary<byte, IVariable> _lookup = new();
        // ^For faster retrieval by ID. Must be kept in sync with the lists.
        public event Action<IVariable> PreVariableRemoved = delegate { };

        public event Action<IVariable> VariableRemoved = delegate { };

        public IVariable RemoveMuscariAtIndex(int index, bool triggerSignals = true)
        {
            if (index < 0 || index >= _muscariables.Count)
            {
                string errorMessage = $"Index {index} is out of range for muscariables. Valid range is " +
                    $"0 to {_muscariables.Count - 1}. No variable removed.";
                throw new IndexOutOfRangeException(errorMessage);
            }
            Muscariable toRemove = _muscariables[index];
            RemoveFromCaches(toRemove, triggerSignals);
            return toRemove;
        }

        public void Initialize(IList<Muscariable> initMuscaris, IList<Variable> initLegacies)
        {
            Initialize();
            AddMultiVars(initMuscaris);

            // For the sake of backwards compatibility with Fungus projects, we won't convert 
            // any legacies we're being initialized with. At least, not here.
            for (int i = 0; i < initLegacies.Count; i++)
            {
                Variable legacy = initLegacies[i];
                _legacyVariables.Add(legacy);
                RegisterIntoVarLookup(new[] { legacy });
            }
        }

        public void AddMultiVars(IEnumerable<IVariable> toAdd)
        {
            EnsureInitialized();
            foreach (var elem in toAdd)
            {
                AddVariable(elem);
            }
        }

        private bool IsRegistered(IVariable variable)
        {
            EnsureLookupIsBuilt();
            if (variable == null)
            {
                return false;
            }

            foreach (var existing in _lookup.Values)
            {
                if (ReferenceEquals(existing, variable))
                {
                    return true;
                }
            }

            return false;
        }

        private bool _lookupIsBuilt;

        /// <summary>
        /// The lookup isn't saved, so it starts out empty whenever the variables are loaded.
        /// Something that never gets Awake or OnEnable (a prefab asset's Flowchart, say)
        /// wouldn't find any of its variables without this.
        /// </summary>
        private void EnsureLookupIsBuilt()
        {
            bool lookupMissesVariables = _lookup != null && _lookup.Count == 0 &&
                _muscariables.Count + _legacyVariables.Count > 0;
            if (!_lookupIsBuilt || _lookup == null || lookupMissesVariables)
            {
                Refresh();
            }
        }

        /// <summary>
        /// Adds a variable to the manager before returning it. If the variable is already registered, it 
        /// will not be added again. If the variable is a legacy var, a Muscariable version of it will 
        /// be created, added, and returned instead.
        /// </summary>
        public IVariable AddVariable(IVariable toAdd)
        {
            EnsureInitialized();
            Muscariable result = AddAsMuscari(toAdd);
            return result;
        }

        /// <summary>
        /// Adds a variable to the manager, converting it to a Muscari beforehand as appropriate. 
        /// Returns the Muscariable that was added, or null if the variable was already registered 
        /// and thus not added.
        /// </summary>
        public Muscariable AddAsMuscari(IVariable toAdd)
        {
            EnsureInitialized();
            return InsertAsMuscari(_muscariables.Count, toAdd);
        }

        /// <summary>
        /// Like <see cref="AddVariable(IVariable)"/>, but puts the variable at the given
        /// position among the Muscariables (which come first in <see cref="Variables"/>)
        /// rather than at the end of them. Returns the Muscariable that was added, or null
        /// if the variable was already registered and thus not added.
        /// </summary>
        public Muscariable Insert(int index, IVariable toAdd)
        {
            EnsureInitialized();
            if (index < 0 || index > _muscariables.Count)
            {
                string errorMessage = $"Index {index} is out of range for inserting. Valid range is " +
                    $"0 to {_muscariables.Count}. No variable added.";
                throw new ArgumentOutOfRangeException(nameof(index), errorMessage);
            }

            return InsertAsMuscari(index, toAdd);
        }

        private Muscariable InsertAsMuscari(int index, IVariable toAdd)
        {
            if (IsRegistered(toAdd))
            {
                return null;
            }

            Muscariable muscari = toAdd.ToMuscariable();
            // A conversion is a new object every time, so the check above can't tell
            // whether we've added its original before. Anything else with a taken key is a
            // variable of its own, which Integrate renames.
            bool wasConverted = !ReferenceEquals(muscari, toAdd);
            if (wasConverted && HasMatchFor(muscari))
            {
                return null;
            }

            Integrate(muscari, index);
            return muscari;
        }

        // Why not compare ids? To avoid a false negative. If we added that var already, we
        // might've changed the muscari ver's id so it doesn't share one with any other
        // muscaris we might've already had at the time.
        private bool HasMatchFor(Muscariable muscari)
        {
            for (int i = 0; i < _muscariables.Count; i++)
            {
                var existing = _muscariables[i];
                bool sameKey = existing.Key == muscari.Key;
                bool sameContentType = existing.ContentType == muscari.ContentType;
                bool sameValue = Equals(existing.BoxedValue, muscari.BoxedValue);
                bool sameScope = existing.Scope == muscari.Scope;
                bool alreadyAddedIt = sameKey && sameContentType && sameValue && sameScope;
                // Why not check for the same id? To avoid a false positive. If we added
                // that var already, we might've changed the muscari var's id so it doesn't
                // share one with any others we might've already had at the time.
                if (sameKey && sameContentType && sameValue && sameScope)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Adds the given Muscariable to the caches, ensuring it has a valid ID and key, 
        /// and setting its owner and parent flowchart references. Also sends the signal
        /// for var-adding.
        /// </summary>
        private void Integrate(Muscariable toAdd, int? index = null)
        {
            toAdd.Key = UniqueKeyGenerator.GetUniqueKeyFor(toAdd.Key, Variables, null);
            toAdd.ParentFlowchart = VarOwner as Flowchart;
            toAdd.Owner = _varOwner;

            // One that joins mid-game starts with what it has now
            if (VarOwner is UnityObj ownerUnityObj && Application.IsPlaying(ownerUnityObj))
            {
                RecordStartValue(toAdd, playing: true);
            }

            AddToCaches(toAdd, index: index);
        }

        // The index is only for Muscariables, with null meaning the end
        private void AddToCaches(IVariable toAdd, bool triggerSignals = true, int? index = null)
        {
            EnsureLookupIsBuilt();
            if (triggerSignals)
            {
                PreVariableAdded(toAdd);
            }

            if (toAdd is Muscariable)
            {
                _muscariables.Insert(index ?? _muscariables.Count, toAdd as Muscariable);
            }
            else if (toAdd is Variable)
            {
                _legacyVariables.Add(toAdd as Variable);
            }

            EnsureValidIdFor(toAdd);
            _lookup[toAdd.ItemId] = toAdd;
            MarkOwnerAsDirty();

            if (triggerSignals)
            {
                VariableAdded(toAdd);
                if (!OwnerIsDetached)
                {
                    VariableSignals.VariableAdded(toAdd);
                }
            }
        }

        public event Action<IVariable> PreVariableAdded = delegate { };
        public event Action<IVariable> VariableAdded = delegate { };

        /// <summary>
        /// Meant to be called through Unity's OnEnable message. This function ensures that 
        /// all variables have valid IDs, and initializes them with their start values if 
        /// the application is playing. It also registers the manager with the 
        /// SceneObjectReferenceRestorer so that it can restore references for this manager 
        /// when scenes are loaded. This is important because if the manager is disabled, 
        /// it may be in a state where it can't properly restore references 
        /// (for example, if it's been destroyed but not yet removed from the scene), 
        /// and trying to do so could cause errors.
        /// </summary>
        public void OnEnable()
        {
            if (VarOwner is UnityObj ownerUnityObj)
            {
                EnsureValidAndUniqueIdsForAllOurVars();
                foreach (var elem in _lookup.Values)
                {
                    RecordStartValue(elem, Application.IsPlaying(ownerUnityObj));
                }
            }
            Refresh();
        }

        // Only once per variable while playing, or disabling and re-enabling a Flowchart
        // would make whatever its variables had changed to the new start values.
        // Never outside Play Mode: there it changes what gets saved, so a prefab's instance
        // would override its start values just by being enabled.
        private static void RecordStartValue(IVariable variable, bool playing)
        {
            if (variable is not Muscariable muscari)
            {
                variable.Init(variable.BoxedValue); // Legacy ones guard themselves
                return;
            }

            if (playing && !muscari.StartValueRecordedInPlay)
            {
                muscari.Init(muscari.BoxedValue);
                muscari.StartValueRecordedInPlay = true;
            }
        }

        /// <summary>
        /// Meant to be called through Unity's OnDisable message. This function unregisters the 
        /// manager from the SceneObjectReferenceRestorer so that it won't try to restore 
        /// references for this manager while it's disabled. This is important because if 
        /// the manager is disabled, it may be in a state where it can't properly restore 
        /// references (for example, if it's been destroyed but not yet removed from the 
        /// scene), and trying to do so could cause errors.
        /// </summary>
        public void OnDisable()
        {
            // No-op for now, but we might want to add some cleanup logic here in the
            // future, and if we do, this is where it should go.
        }

        public void Refresh()
        {
            RemoveAllNulls();
            _lookup ??= new Dictionary<byte, IVariable>();
            _lookup.Clear();
            RegisterIntoVarLookup(_muscariables);
            RegisterIntoVarLookup(_legacyVariables);
            EnsureValidAndUniqueIdsForAllOurVars();
            // Before the event, since its listeners may well look variables up
            _lookupIsBuilt = true;
            Refreshed();
        }

        private void RemoveAllNulls()
        {
            _muscariables.RemoveAll(var => var == null);
            _legacyVariables.RemoveAll(var => var == null);
        }

        public event Action Refreshed = delegate { };

        private void RegisterIntoVarLookup(IEnumerable<IVariable> varsToRegister)
        {
            foreach (var elem in varsToRegister)
            {
                EnsureValidIdFor(elem);
                _lookup[elem.ItemId] = elem;

                // Owners aren't serialized. The VarOwner setter only updates variables that
                // are already in the lookup, so variables that were deserialized (after a
                // domain reload, scene load, etc.) would otherwise never get their owner,
                // and anything that stores a reference to them (like VariableReference)
                // would save an empty owner.
                if (elem is not LegacyVariable) 
                {
                    elem.Owner = VarOwner;
                }
            }
        }

        private void EnsureValidIdFor(IVariable iVar)
        {
            // It is possible that the var we're given is already registered under a valid ID.
            // In that case, we want to ignore it.
            _lookup.TryGetValue(iVar.ItemId, out IVariable varWithThatId);
            bool alreadyRegistered = varWithThatId != null && ReferenceEquals(varWithThatId, iVar);
            if (alreadyRegistered)
            {
                return;
            }

            while (iVar.ItemId == Muscariable.InvalidId || _lookup.ContainsKey(iVar.ItemId))
            {
                iVar.ItemId = NextValidVarID();
            }
        }

        /// <summary>
        /// Validates the IDs of all variables in this manager, ensuring that each 
        /// one has a unique and valid ID.
        /// </summary>
        public void EnsureValidAndUniqueIdsForAllOurVars()
        {
            var varsToCheck = Variables;
            for (int i = 0; i < varsToCheck.Count; i++)
            {
                var elem = varsToCheck[i];
                EnsureValidIdFor(elem);
                _lookup[elem.ItemId] = elem;
            }
        }

        /// <summary>
        /// An ID that none of this manager's variables has, nor any in
        /// <paramref name="alsoTaken"/>: for variables the manager doesn't hold, such as
        /// legacy components that haven't been migrated yet.
        /// </summary>
        internal byte ReserveId(ICollection<byte> alsoTaken)
        {
            EnsureLookupIsBuilt();
            EnsureInitialized();

            // NextValidVarID only gives out 1 to 254, so that many tries cover them all
            const int idCount = byte.MaxValue - 1;
            for (int i = 0; i < idCount; i++)
            {
                byte candidate = NextValidVarID();
                bool isFree = !_lookup.ContainsKey(candidate) && !alsoTaken.Contains(candidate);
                if (isFree)
                {
                    MarkOwnerAsDirty();
                    return candidate;
                }
            }

            string errorMessage = $"No variable IDs are left in {VarOwner}.";
            throw new InvalidOperationException(errorMessage);
        }

        /// <summary>
        /// Returns the next valid variable ID for a new variable,
        /// incrementing the internal counter for the next valid ID in the process.
        /// </summary>
        private byte NextValidVarID()
        {
            #region Wrap around if we hit the max value
            if (_nextValidVarID == byte.MaxValue)
            {
                _nextValidVarID = 1;
            }
            #endregion

            byte toReturn = _nextValidVarID;
            _nextValidVarID++;
            return toReturn;
        }

        /// <summary>
        /// Returns a defensive copy of the list of variables in this manager. Modifying
        /// the returned list will not modify this manager's internal list. However, you
        /// can still modify the variables themselves, since the ones in the returned
        /// list are the same instances as the ones in this manager.
        /// </summary>
        public IReadOnlyList<IVariable> Variables
        {
            get
            {
                var result = new List<IVariable>(_muscariables.Count + _legacyVariables.Count);
                result.AddRange(_muscariables);
                result.AddRange(_legacyVariables);
                return result;
            }
        }

        /// <summary>
        /// The owner of the variables this manager handles. This is used for determining things like
        /// which Flowchart a variable belongs to, and for sending signals about variable changes.
        /// By default, this is set to the manager itself, but it can be set to something else if
        /// needed (for example, if this here is being used as a sub-manager for another object
        /// that should be considered the real owner).
        /// <br></br><br></br>
        /// This property's setter makes sure to update the variables' Owner fields to that of the
        /// value you're setting. Bookkeeping and whatnot.
        /// </summary>
        public IVariableSource VarOwner
        {
            get
            {
                // Not ??=: a destroyed owner (a Flowchart, say) isn't null to C#
                if (UnityNull.IsNullOrDestroyed(_varOwner))
                {
                    _varOwner = this;
                }

                return _varOwner;
            }
            set
            {
                if (!ReferenceEquals(_varOwner, value))
                {
                    _varOwner = UnityNull.IsNullOrDestroyed(value) ?
                        this :
                        value;

                    foreach (var elem in _lookup.Values)
                    {
                        if (elem is not LegacyVariable)
                        {
                            elem.Owner = _varOwner;
                        }
                    }
                }
            }
        }

        private IVariableSource _varOwner;

        public void RemoveVariable(IVariable toRemove)
        {
            EnsureLookupIsBuilt();
            bool alreadyRegistered = false;
            foreach (var elem in _lookup.Values)
            {
                if (ReferenceEquals(elem, toRemove))
                {
                    alreadyRegistered = true;
                    break;
                }
            }

            if (!alreadyRegistered)
            {
                return;
            }

            RemoveFromCaches(toRemove);
        }

        public void RemoveVariable(string name, StringComparison strCompare = StringComparison.Ordinal)
        {
            var toRemove = GetVariable(name, strCompare);
            if (toRemove != null)
            {
                RemoveVariable(toRemove);
            }
        }

        public IVariable GetVariable(byte id)
        {
            EnsureLookupIsBuilt();

            _lookup.TryGetValue(id, out IVariable result);
            return result;
        }

        public bool Contains(IVariable var)
        {
            EnsureLookupIsBuilt();
            return _lookup.TryGetValue(var.ItemId, out IVariable found) && found == var;
        }

        public void ResetAll()
        {
            EnsureLookupIsBuilt();
            foreach (var variable in _lookup.Values)
            {
                variable.OnReset();
            }
        }


        /// <summary>
        /// Gets a variable by name, returning it as the specified generic type 
        /// if it is of that type. Null otherwise.
        /// </summary>
        public IVariable<TContent> GetVariable<TContent>(string name,
            StringComparison strCompare = StringComparison.Ordinal)
        {
            EnsureLookupIsBuilt();
            foreach (var variable in _lookup.Values)
            {
                if (variable.Key.Equals(name, strCompare))
                {
                    return variable as IVariable<TContent>;
                }
            }

            return null;
        }

        public Muscariable AddNewVariableOfContentType<T>(string key, T defaultValue,
            AccessScope scope = AccessScope.Private)
        {
            return AddNewVariableOfContentType(typeof(T), key, defaultValue, scope);
        }

        public Muscariable AddNewVariableOfContentType(Type contentType, string key,
            object defaultValue, AccessScope scope = AccessScope.Private)
        {
            EnsureInitialized();
            Muscariable muscaVar = VariableFactory.CreateByContentType(contentType, null);
            muscaVar.Key = key;
            muscaVar.BoxedValue = defaultValue;
            muscaVar.Init(muscaVar.BoxedValue);
            muscaVar.Scope = scope;
            Integrate(muscaVar);
            return muscaVar;
        }

        public Muscariable AddVariable(Muscariable toAdd)
        {
            EnsureInitialized();
            return AddAsMuscari(toAdd);
        }

        public void RemoveVariable(Muscariable toRemove)
        {
            RemoveVariable(toRemove as IVariable);
        }

        /// <summary>
        /// Gets a variable by its ID, returning it as the specified generic type 
        /// if it is of that type. Null otherwise.
        /// </summary>
        public T GetVariable<T>(byte itemId) where T : class, IVariable
        {
            EnsureLookupIsBuilt();
            _lookup.TryGetValue(itemId, out IVariable found);
            T result = found as T;
            return result;
        }

        /// <summary>
        /// Returns a list of the variables this manager has that are of the 
        /// specified variable type. If you just want to get variables of a
        /// certain <i>content</i> type, use GetMultiVariablesOfContentType instead.
        /// </summary>
        public IList<T> GetMultiVariablesOfType<T>(bool strict = false) where T : IVariable
        {
            IList<IVariable> raw = GetMultiVariablesOfType(typeof(T), strict);
            IList<T> result = new List<T>();

            for (int i = 0; i < raw.Count; i++)
            {
                if (raw[i] is T typed)
                {
                    result.Add(typed);
                }
            }

            return result;
        }

        /// <summary>
        /// Returns a list of the variables this manager has that are of the 
        /// specified variable type. If strict is true, only variables whose 
        /// type is <i>exactly</i> varType will be returned. If strict is false, 
        /// variables whose type is varType or any subclass thereof will 
        /// be returned.
        /// <br></br> <br></br>
        /// If you just want to get variables of a certain <i>content</i> type,
        /// use GetMultiVariablesOfContentType instead.
        /// </summary>
        public IList<IVariable> GetMultiVariablesOfType(Type varType, bool strict = false)
        {
            EnsureLookupIsBuilt();
            IList<IVariable> result = new List<IVariable>();

            foreach (var variable in _lookup.Values)
            {
                bool isMatch;
                if (strict)
                {
                    isMatch = variable.GetType() == varType;
                }
                else
                {
                    isMatch = varType.IsAssignableFrom(variable.GetType());
                }

                if (isMatch)
                {
                    result.Add(variable);
                }
            }

            return result;
        }

        public IList<T> GetMultiVariablesOfContentType<T>()
        {
            IList<IVariable> raw = GetMultiVariablesOfContentType(typeof(T));
            IList<T> result = new List<T>();

            for (int i = 0; i < raw.Count; i++)
            {
                if (raw[i] is T typed)
                {
                    result.Add(typed);
                }
            }

            return result;
        }

        public IList<IVariable> GetMultiVariablesOfContentType(Type contentType,
            bool strict = false)
        {
            EnsureLookupIsBuilt();
            IList<IVariable> result = new List<IVariable>();

            foreach (var variable in _lookup.Values)
            {
                bool isMatch;
                if (strict)
                {
                    isMatch = variable.ContentType == contentType;
                }
                else
                {
                    isMatch = contentType.IsAssignableFrom(variable.ContentType);
                }

                if (isMatch)
                {
                    result.Add(variable);
                }
            }

            return result;
        }

        public TVarType AddNewMuscari<TValueType, TVarType>(string key = "", 
            TValueType initValue = default,
            AccessScope scope = AccessScope.Private) where TVarType : 
            Muscariable<TValueType>, new()
        {
            EnsureInitialized();
            TVarType result = new TVarType();
            result.Value = initValue;
            result.Scope = scope;
            result.Key = key;
            Integrate(result);
            return result;
        }

        public byte NextId { get; }

        public string UniqueId
        {
            get
            {
                if (VarOwner != this)
                {
                    return VarOwner.UniqueId;
                }
                else
                {
                    return string.Empty;
                }
            }
        }

        /// <summary>
        /// Returns the total number of variables in this manager. You'd 
        /// best use this instead of Variables.Count, since that property 
        /// returns a defensive list instead of the actual one. Using 
        /// that to get the var-count can get expensive if this has a 
        /// lot of variables and you are calling it frequently.
        /// This property gets you the count without the extra overhead.
        /// </summary>
        public int VariableCount
        {
            get
            {
                EnsureLookupIsBuilt();
                return _lookup.Count;
            }
        }

        IReadOnlyList<Muscariable> IVariableSource<Muscariable>.Variables
        {
            get
            {
                IReadOnlyList<IVariable> vars = Variables;
                var result = new List<Muscariable>(vars.Count);

                for (int i = 0; i < vars.Count; i++)
                {
                    if (vars[i] is Muscariable muscariable)
                    {
                        result.Add(muscariable);
                    }
                    else
                    {
                        throw new InvalidCastException(
                            $"Unable to cast variable of type " +
                            $"{vars[i].GetType().Name} to {nameof(Muscariable)}.");
                    }
                }

                return result;
            }
        }

        public string Name
        {
            get => NameOfOwner();
            set
            {
                string warningMessage = $"Attempted to set the name of " +
                    $"VariableManager for {NameOfOwner()}. This is not " +
                    $"allowed, since the manager's name is determined by " +
                    $"its owner. The name will remain unchanged.";
                Debug.LogWarning(warningMessage);
            }
        }

        /// <summary>
        /// Null without a live owner other than this manager. A destroyed owner's name can't be
        /// read, and once the owner defaults to this manager, asking it would ask this property
        /// again, forever.
        /// </summary>
        private string NameOfOwner()
        {
            bool hasOtherLiveOwner = UnityNull.IsAlive(_varOwner) && !ReferenceEquals(_varOwner, this);
            if (!hasOtherLiveOwner)
            {
                return null;
            }

            return _varOwner.Name;
        }

        public IVariable<TValHeld> AddNewVariable<TValHeld>(string key,
            TValHeld value = default,
            AccessScope scope = AccessScope.Private)
        {
            EnsureInitialized();
            Type valueType = typeof(TValHeld);

            IVariable<TValHeld> newVar = VariableFactory.CreateByContentType(valueType) 
                as IVariable<TValHeld>;

            newVar.Key = UniqueKeyGenerator.GetUniqueKeyFor(key, Variables);
            newVar.Value = value;
            newVar.Scope = scope;

            // AddVariable gives it its ID, and raises VariableAdded itself (and only when it really adds it)
            IVariable toRegister = newVar;
            AddVariable(toRegister);

            UnityObj ownerAsUobj = VarOwner as UnityObj;
            if (ownerAsUobj != null && Application.IsPlaying(ownerAsUobj))
            {
                newVar.Init(value);
            }

            return newVar;
        }

        /// <summary>
        /// This function exists to help make sure we don't lose our vars during 
        /// any setup process (especially those in unit tests). This should be 
        /// called at the beginning of any public function that modifies the 
        /// variables in any way, to ensure that if we haven't been initialized 
        /// yet for some reason, we will be before we try to do anything 
        /// with the vars. 
        /// </summary>
        private void EnsureInitialized()
        {
            if (IsInitted)
            {
                return;
            }

            Refresh();
            UpdateNextValidId();
            IsInitted = true;
        }

        private void UpdateNextValidId()
        {
            byte maxIdInUse = 0;
            FindMaxIdInUse();
            void FindMaxIdInUse()
            {
                foreach (var elem in _lookup.Values)
                {
                    if (elem.ItemId > maxIdInUse)
                    {
                        maxIdInUse = elem.ItemId;
                    }
                }
            }

            // Never lowers the counter: if the highest-numbered variables were deleted,
            // their IDs would otherwise be handed out again
            int fromVariables = maxIdInUse + 1;
            if (fromVariables >= byte.MaxValue)
            {
                _nextValidVarID = 1;
            }
            else if (fromVariables > _nextValidVarID)
            {
                _nextValidVarID = (byte)fromVariables;
            }
        }


        public T GetVariableOfType<T>() where T : class, IVariable
        {
            EnsureLookupIsBuilt();
            foreach (var elem in _lookup.Values)
            {
                if (elem is T typed)
                {
                    return typed;
                }
            }

            return null;
        }

        IVariable IVariableSource.GetVariable(string name, StringComparison strCompare)
        {
            return GetVariable(name, strCompare);
        }

        public IVariable GetVariable(string name,
            StringComparison strCompare = StringComparison.Ordinal)
        {
            EnsureLookupIsBuilt();
            foreach (var variable in _lookup.Values)
            {
                if (variable.Key.Equals(name, strCompare))
                {
                    return variable;
                }
            }

            return null;
        }

        public T GetVariableOfType<T>(string name, 
            StringComparison strCompare = StringComparison.Ordinal) where T : class, IVariable
        {
            return GetVariableOfType(typeof(T), name, strCompare) as T;
        }

        public IVariable GetVariableOfType(Type type, string name, 
            StringComparison strCompare = StringComparison.Ordinal)
        {
            IVariable result = null;
            var found = GetVariable(name, strCompare);
            if (found != null && type.IsAssignableFrom(found.GetType()))
            {
                result = found;
            }
            return result;
        }

        public void ReorderVariables(IList<IVariable> newlyOrderedVars)
        {
            EnsureLookupIsBuilt();
            if (newlyOrderedVars == null || newlyOrderedVars.Count == 0)
            {
                return;
            }

            var orderedSnapshot = new List<IVariable>(newlyOrderedVars.Count);
            for (int i = 0; i < newlyOrderedVars.Count; i++)
            {
                orderedSnapshot.Add(newlyOrderedVars[i]);
            }

            var whatWeGot = new List<IVariable>(_lookup.Values.Count);
            foreach (var variable in _lookup.Values)
            {
                whatWeGot.Add(variable);
            }

            if (!orderedSnapshot.SameContentsAs(whatWeGot as IList<IVariable>))
            {
                Debug.LogWarning("Attempted to reorder variables with a list " +
                    "that doesn't have the same contents as the current variables. " +
                    "Reorder aborted.");
                return;
            }

            Clear();
            AddMultiVars(orderedSnapshot);
            Reordered();
        }

        public event Action Reordered = delegate { };

#if UNITY_EDITOR
        /// <summary>
        /// Makes this manager's Muscariables match the source's, keeping the instances of
        /// those both have (same ItemId and type). See VariableSet.ApplyStateFrom for the
        /// details. Legacy variables are left as they are, since VariableSets can't hold any.
        /// </summary>
        public void ApplyStateFrom(VariableManager source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (ReferenceEquals(source, this))
            {
                return;
            }

            EnsureInitialized();
            Refresh(); // So the lookup reflects what's really in the lists

            RemoveVarsNotMatchedIn(source._muscariables);
            List<Muscariable> ordered = MatchVarsTo(source._muscariables);

            // Matched vars kept their old positions and new ones went on the end, so
            // this only differs from the source's order if something got moved.
            // By reference, since Muscariable's Equals compares values
            bool orderChanged = !_muscariables.SequenceEqual(ordered,
                ReferenceEqualityComparer<Muscariable>.Instance);
            _muscariables.Clear();
            _muscariables.AddRange(ordered);
            _nextValidVarID = source._nextValidVarID;
            MarkOwnerAsDirty();

            if (orderChanged)
            {
                Reordered();
            }
        }

        private void RemoveVarsNotMatchedIn(IReadOnlyList<Muscariable> sourceVars)
        {
            var sourceTypeById = new Dictionary<byte, Type>();
            for (int i = 0; i < sourceVars.Count; i++)
            {
                Muscariable sourceVar = sourceVars[i];
                if (sourceVar is not null)
                {
                    sourceTypeById.TryAdd(sourceVar.ItemId, sourceVar.GetType());
                }
            }

            var toRemove = new List<Muscariable>();
            for (int i = 0; i < _muscariables.Count; i++)
            {
                Muscariable ours = _muscariables[i];
                // Ids get reused, so a matching id alone could be a different variable
                bool isMatched = sourceTypeById.TryGetValue(ours.ItemId, out Type sourceType) &&
                    sourceType == ours.GetType();
                if (!isMatched)
                {
                    toRemove.Add(ours);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                RemoveFromCaches(toRemove[i]);
            }
        }

        /// <summary>
        /// Overwrites the state of the vars we have that the source does too, and adds
        /// copies of the ones we don't. Returns ours in the source's order.
        /// </summary>
        private List<Muscariable> MatchVarsTo(IReadOnlyList<Muscariable> sourceVars)
        {
            var ordered = new List<Muscariable>(sourceVars.Count);
            var claimedIds = new HashSet<byte>();

            for (int i = 0; i < sourceVars.Count; i++)
            {
                Muscariable sourceVar = sourceVars[i];
                if (sourceVar is null)
                {
                    continue;
                }

                // A source with duplicate ids is broken, but the duplicates are still
                // variables the user made, so they come over under fresh ids.
                bool firstWithThisId = claimedIds.Add(sourceVar.ItemId);
                bool weHaveIt = firstWithThisId &&
                    _lookup.TryGetValue(sourceVar.ItemId, out IVariable found) &&
                    found is Muscariable;

                if (weHaveIt)
                {
                    var ours = (Muscariable)_lookup[sourceVar.ItemId];
                    CopyStateInto(sourceVar, ours);
                    ordered.Add(ours);
                    continue;
                }

                Muscariable added = CopyOf(sourceVar);
                if (!firstWithThisId)
                {
                    added.ItemId = Muscariable.InvalidId;
                }

                // Not through Integrate, which could rename the key: the source's keys are
                // already unique among themselves, and they're what we're matching.
                added.Owner = VarOwner;
                added.ParentFlowchart = VarOwner as Flowchart;
                AddToCaches(added);
                ordered.Add(added);
            }

            return ordered;
        }

        /// <summary>
        /// Same approach as VariableSet's Play Mode restore: overwriting keeps the
        /// instance, along with its non-serialized links (Owner and such).
        /// </summary>
        private static void CopyStateInto(Muscariable from, Muscariable to)
        {
            EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(from), to);
        }

        /// <summary>
        /// Not Clone, since that only carries the key, scope, id and value over, into
        /// whatever type is registered for the content type rather than the exact one.
        /// </summary>
        private static Muscariable CopyOf(Muscariable original)
        {
            var copy = (Muscariable)Activator.CreateInstance(original.GetType());
            CopyStateInto(original, copy);
            return copy;
        }
#endif

#if UNITY_EDITOR
        // PlayModeStateChange is an editor type, so this can't exist in builds
        public void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            EnsureLookupIsBuilt();
            if (change == PlayModeStateChange.ExitingEditMode)
            {
                foreach (var variable in _lookup.Values)
                {
                    variable.Init(variable.BoxedValue);
                    // ^To accomodate any changes that might have been made
                    // to the variables while in edit mode, since those changes
                    // won't be serialized and thus would be lost when entering
                    // play mode if we didn't do this.
                }
            }
        }
#endif

        public void RemoveAll(Predicate<IVariable> match)
        {
            EnsureLookupIsBuilt();
            var toRemove = new List<IVariable>();

            foreach (var elem in _lookup.Values)
            {
                if (match(elem))
                {
                    toRemove.Add(elem);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                RemoveVariable(toRemove[i]);
            }
        }

        public Muscariable AddNewVariableOfContentType(Type contentType, string key)
        {
            var result = VariableFactory.CreateByContentType(contentType, null);
            result.Key = key;
            Integrate(result);
            return result;
        }

        private void MarkOwnerAsDirty()
        {
#if UNITY_EDITOR
            if (VarOwner is UnityObj unityObj)
            {
                EditorUtility.SetDirty(unityObj);
            }
#endif
        }

        public void Dispose()
        {
            Clear();
            GetRidOfEvents();
        }

        /// <summary>
        /// Drops everything listening to this manager, leaving the variables alone. For when
        /// whatever holds the manager is going away, rather than its variables being deleted.
        /// </summary>
        public void StopNotifying()
        {
            GetRidOfEvents();
        }

        private void GetRidOfEvents()
        {
            VariableAdded = delegate { };
            VariableRemoved = delegate { };
            PreVariableAdded = delegate { };
            PreVariableRemoved = delegate { };
            Refreshed = delegate { };
            Reordered = delegate { };
        }

        public void ResetAllVars()
        {
            EnsureLookupIsBuilt();
            var snapshot = new List<IVariable>(_lookup.Values.Count);
            foreach (var variable in _lookup.Values)
            {
                snapshot.Add(variable);
            }

            for (int i = 0; i < snapshot.Count; i++)
            {
                snapshot[i].OnReset();
            }
        }
    }
}