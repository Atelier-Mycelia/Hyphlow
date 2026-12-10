using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;
using System.Globalization;
using LegacyVar = AtMycelia.Hyphlow.Variable;
using Type = System.Type;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// Brings variables saved by earlier versions up to date, keeping their key, id, scope
    /// and value so that anything pointing at them by id keeps working. Hyphration's steps
    /// are built on it.
    ///
    /// Three kinds of variable get migrated:
    /// - Legacy (Fungus-style) Variable components, which become Muscariables. Only Flowcharts
    ///   have these; Variable Sets are ScriptableObjects and can't hold components.
    /// - Int, Float and Double Muscariables, which become NumberMuscariables. (Legacy
    ///   integers, floats and doubles skip the middle step and go straight to that.)
    /// - VectorTwo, VectorThree and VectorFour Muscariables, which become VectorMuscariables.
    ///   (Legacy Vector2s, Vector3s and Vector4s skip the middle step here too.)
    ///
    /// Legacy Quaternions have no Muscariable of their own: they become VectorMuscariables
    /// holding their Euler angles.
    /// </summary>
    public static class LegacyVariableConverter
    {
        /// <summary>
        /// Which of the conversions to do. Hyphration runs them as separate steps; the default
        /// is all of them. These pick which existing
        /// Muscariables get superseded; legacy components always go straight to the final type,
        /// so each variable shows up in the log once.
        /// </summary>
        [System.Flags]
        public enum Kinds
        {
            LegacyComponents = 1,
            Numbers = 2,
            Vectors = 4,
            All = LegacyComponents | Numbers | Vectors
        }

        /// <summary>
        /// What <see cref="Migration.Kind"/> says for a legacy component that was removed
        /// because a Muscariable already stood in for it.
        /// </summary>
        public const string DuplicateKind = "Duplicate variable";

        /// <summary>
        /// What happened to one variable during a migration.
        /// </summary>
        public sealed class Migration
        {
            public string Key { get; set; }

            /// <summary>
            /// What was migrated, when it isn't a variable (see
            /// <see cref="LegacyHandlerConverter"/>, whose entries use the Block's name as
            /// the key). Null means a variable.
            /// </summary>
            public string Kind { get; set; }

            public string FromType { get; set; }
            public string ToType { get; set; }

            /// <summary>
            /// Why the item was left as it was. Null means it was migrated.
            /// </summary>
            public string SkipReason { get; set; }
            public bool WasSkipped => SkipReason != null;

            /// <summary>
            /// The Flowchart the variable was on, or empty for Variable Sets.
            /// </summary>
            public string Source { get; set; }
        }

        /// <summary>
        /// How many variables <see cref="MigrateFlowchart"/> would convert.
        /// </summary>
        public static int CountMigratable(Flowchart flowchart, Kinds kinds = Kinds.All)
        {
            if (flowchart == null)
            {
                return 0;
            }

            int migratableCount = kinds.HasFlag(Kinds.LegacyComponents) ?
                CollectMigratable(flowchart).Count :
                0;
            int supersededCount = WithoutInherited(flowchart,
                CollectSuperseded(flowchart.Variables, kinds), warn: false).Count;
            return migratableCount + supersededCount;
        }

        private static List<LegacyVar> CollectMigratable(Flowchart flowchart,
            List<Migration> migrations = null)
        {
            var results = new List<LegacyVar>();
			LegacyVar[] found = flowchart.GetComponents<LegacyVar>();
            for (int i = 0; i < found.Length; i++)
            {
				LegacyVar candidate = found[i];
                if (candidate == null)
                {
                    continue;
                }

                if (PrefabUtility.IsPartOfPrefabInstance(candidate))
                {
                    string logMessage = $"Skipped legacy variable '{candidate.Key}' on " +
                        $"'{flowchart.name}': it belongs to a prefab instance, so it has to be " +
                        "migrated in the prefab itself.";
                    Debug.LogWarning(logMessage, candidate);
                    var newMigration = new Migration
                    {
                        Key = candidate.Key,
                        FromType = candidate.GetType().Name,
                        Source = flowchart.name,
                        SkipReason = "It belongs to a prefab instance, so it has to be " +
                            "migrated in the prefab itself"
                    };
                    migrations?.Add(newMigration);
                    continue;
                }

                results.Add(candidate);
            }

            return results;
        }

        /// <summary>
        /// Converts the flowchart's out-of-date variables and destroys the legacy components
        /// they came from. Legacy variables that are part of a prefab instance are left alone,
        /// since a scene can't remove components that belong to the prefab; the prefab itself
        /// is where those get migrated. The converted variables take their originals' places
        /// in the list, unless such a variable is left over (see <see cref="RestoreOrder"/>).
        /// Returns how many were converted, and describes each one in
        /// <paramref name="migrations"/> if it's given.
        /// </summary>
        public static int MigrateFlowchart(Flowchart flowchart, bool recordUndo,
            List<Migration> migrations = null, Kinds kinds = Kinds.All)
        {
            if (flowchart == null)
            {
                return 0;
            }

            List<LegacyVar> legacyVars = kinds.HasFlag(Kinds.LegacyComponents) ?
                CollectMigratable(flowchart, migrations) :
                new List<LegacyVar>();
            List<Muscariable> supersededMuscaris = CollectSuperseded(flowchart.Variables, kinds);
            List<Muscariable> numerics = WithoutInherited(flowchart, supersededMuscaris,
            warn: true, migrations);
            bool noVarsToMigrate = legacyVars.Count == 0 && numerics.Count == 0;
            if (noVarsToMigrate)
            {
                return 0;
            }

            if (recordUndo)
            {
                Undo.RecordObject(flowchart, "Migrate variables");
            }

            var intendedOrder = new List<IVariable>(flowchart.Variables);

            for (int i = 0; i < legacyVars.Count; i++)
            {
				LegacyVar legacy = legacyVars[i];
                // If this legacy var is still registered, remove it first so its ID/key can be reused.
                flowchart.RemoveVariable(legacy);
                Muscariable converted = ConvertKeepingIdentity(legacy, legacy.Scope);

                // An earlier automatic migration may have already made a Muscariable out of
                // this component and left the component behind. Adding another would only
                // duplicate it under a new key.
                Muscariable existing = FindEquivalent(flowchart.Variables, converted);
                if (existing != null)
                {
                    if (legacy.ItemId != LegacyVar.InvalidID && legacy.ItemId != existing.ItemId)
                    {
                        RedirectReferences(flowchart, legacy.ItemId, existing.ItemId, recordUndo);
                    }

                    intendedOrder.RemoveAll(entry => ReferenceEquals(entry, legacy));
                    migrations?.Add(new Migration
                    {
                        Key = legacy.Key,
                        Kind = DuplicateKind,
                        FromType = legacy.GetType().Name,
                        ToType = existing.GetType().Name,
                        Source = flowchart.name
                    });
                }
                else
                {
                    flowchart.AddVariable(converted);
                    NoteReplacement(intendedOrder, legacy, converted);
                    migrations?.Add(Describe(legacy.Key, legacy, converted, flowchart.name));
                }

                if (recordUndo)
                {
                    Undo.DestroyObjectImmediate(legacy);
                }
                else
                {
                    UnityObj.DestroyImmediate(legacy);
                }
            }

            for (int i = 0; i < numerics.Count; i++)
            {
                Muscariable old = numerics[i];
                flowchart.RemoveVariable(old);
                Muscariable replacement = Supersede(old, old.Scope);
                flowchart.AddVariable(replacement);
                NoteReplacement(intendedOrder, old, replacement);
                Migration desc = Describe(old.Key, old, replacement, flowchart.name);
                migrations?.Add(desc);
            }

            RestoreOrder(intendedOrder, flowchart.Variables, flowchart.ReorderVariables);

            EditorUtility.SetDirty(flowchart);
            flowchart.TryGetComponent<VariableManagerComponent>(out var manager);
            if (manager != null)
            {
                EditorUtility.SetDirty(manager);
            }

            return legacyVars.Count + numerics.Count;
        }

        /// <summary>
        /// How many variables <see cref="MigrateSet"/> would convert.
        /// </summary>
        public static int CountMigratable(VariableSet set, Kinds kinds = Kinds.All)
        {
            if (set == null)
            {
                return 0;
            }

            return CollectSuperseded(set.Variables, kinds).Count;
        }

        /// <summary>
        /// Converts the set's out-of-date Muscariables. Legacy (MonoBehaviour) Variables
        /// aren't handled, since a ScriptableObject can't hold components. The converted
        /// variables take their originals' places in the list. Returns how many were converted, and
        /// describes each one in <paramref name="migrations"/> if it's given.
        /// </summary>
        public static int MigrateSet(VariableSet set, List<Migration> migrations = null,
            Kinds kinds = Kinds.All)
        {
            if (set == null)
            {
                return 0;
            }

            List<Muscariable> numerics = CollectSuperseded(set.Variables, kinds);
            var intendedOrder = new List<IVariable>(set.Variables);

            #region Migrate Muscariables
            for (int i = 0; i < numerics.Count; i++)
            {
                Muscariable old = numerics[i];
                set.RemoveVariable(old);
                Muscariable replacement = Supersede(old, AccessScope.Global);
                set.AddVariable(replacement);
                NoteReplacement(intendedOrder, old, replacement);
                migrations?.Add(Describe(old.Key, old, replacement, string.Empty));
            }
            #endregion

            RestoreOrder(intendedOrder, set.Variables, set.ReorderVariables);

            int migrated = numerics.Count;
            if (migrated > 0)
            {
                EditorUtility.SetDirty(set);
            }

            return migrated;
        }

        /// <summary>
        /// Whether the variable is of one of the types that NumberMuscariable replaces.
        /// </summary>
        public static bool IsSupersededNumber(IVariable variable)
        {
            return variable is IntMuscariable ||
                variable is FloatMuscariable ||
                variable is DoubleMuscariable;
        }

        /// <summary>
        /// Whether the variable is of one of the types that VectorMuscariable replaces.
        /// </summary>
        public static bool IsSupersededVector(IVariable variable)
        {
            return variable is VectorTwoMuscariable ||
                variable is VectorThreeMuscariable ||
                variable is VectorFourMuscariable;
        }

        private static bool IsSuperseded(IVariable variable, Kinds kindsWeCareAbout)
        {
            bool supersededNumber = kindsWeCareAbout.HasFlag(Kinds.Numbers) && IsSupersededNumber(variable);
            bool supersededVector = kindsWeCareAbout.HasFlag(Kinds.Vectors) && IsSupersededVector(variable);
            return supersededNumber || supersededVector;
        }

        private static Muscariable Supersede(Muscariable old, AccessScope scope)
        {
            return IsSupersededVector(old) ? 
            ToVector(old, scope) : 
            ToNumber(old, scope);
        }

        // Reference comparisons throughout, since Muscariables compare by value
        private static void NoteReplacement(List<IVariable> intendedOrder, IVariable old,
            IVariable replacement)
        {
            for (int i = 0; i < intendedOrder.Count; i++)
            {
                if (ReferenceEquals(intendedOrder[i], old))
                {
                    intendedOrder[i] = replacement;
                    return;
                }
            }
        }

        /// <summary>
        /// Migrating removes each old variable and appends its replacement, so this puts the
        /// replacements back where the originals were. It skips the reorder if a legacy
        /// Variable is still registered (one on a prefab instance, say), since reordering
        /// re-adds every variable, which would convert that one behind the user's back.
        /// </summary>
        private static void RestoreOrder(List<IVariable> intendedOrder,
            IReadOnlyList<IVariable> current, System.Action<IList<IVariable>> reorder)
        {
            var finalOrder = new List<IVariable>(current.Count);
            for (int i = 0; i < intendedOrder.Count; i++)
            {
                if (ContainsReference(current, intendedOrder[i]))
                {
                    finalOrder.Add(intendedOrder[i]);
                }
            }

            for (int i = 0; i < current.Count; i++)
            {
                if (current[i] is LegacyVar)
                {
                    return;
                }

                if (!ContainsReference(finalOrder, current[i]))
                {
                    finalOrder.Add(current[i]);
                }
            }

            bool alreadyInOrder = true;
            for (int i = 0; i < current.Count && alreadyInOrder; i++)
            {
                alreadyInOrder = ReferenceEquals(current[i], finalOrder[i]);
            }

            if (!alreadyInOrder)
            {
                reorder(finalOrder);
            }
        }

        private static bool ContainsReference(IReadOnlyList<IVariable> list, IVariable item)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], item))
                {
                    return true;
                }
            }
            return false;
        }

        private static Migration Describe(string key, IVariable from, IVariable to, string source)
        {
            return new Migration
            {
                Key = key,
                FromType = from.GetType().Name,
                ToType = to.GetType().Name,
                Source = source
            };
        }
    
        private static Muscariable ConvertKeepingIdentity(LegacyVar legacy, AccessScope scope)
        {
            if (legacy is QuaternionVariable rotation)
            {
                return ToEulerVector(rotation, scope);
            }

            Muscariable migrated = legacy.ToMuscariable();
            migrated.Key = legacy.Key;
            migrated.ItemId = legacy.ItemId;
            migrated.Scope = scope;
            migrated.BoxedValue = legacy.BoxedValue;

            return IsSuperseded(migrated, Kinds.All) ? 
            Supersede(migrated, scope) : 
            migrated;
        }

        // The raw x, y, z and w of a quaternion mean nothing to someone editing it
        private static VectorMuscariable ToEulerVector(QuaternionVariable legacy, AccessScope scope)
        {
            var vector = new VectorMuscariable
            {
                Key = legacy.Key,
                ItemId = legacy.ItemId,
                Scope = scope,
                Dimension = VectorDimension.ThreeD
            };
            Quaternion baseQuat = legacy.Value;
            Vector4 initVal = (Vector4)baseQuat.eulerAngles;
            vector.Init(initVal);
            return vector;
        }

        /// <summary>
        /// Integers become whole-numbers-only Numbers, so that they keep behaving like
        /// integers. Floats and doubles are taken as they are.
        /// </summary>
        private static NumberMuscariable ToNumber(Muscariable old, AccessScope scope)
        {
            double start, current;
            bool wholeNumsOnly = false;
            switch (old)
            {
                case IntMuscariable intVar:
                    start = intVar.StartValue;
                    current = intVar.Value;
                    wholeNumsOnly = true;
                    break;

                case FloatMuscariable floatVar:
                    start = FloatToDouble(floatVar.StartValue);
                    current = FloatToDouble(floatVar.Value);
                    break;

                case DoubleMuscariable doubleVar:
                    start = doubleVar.StartValue;
                    current = doubleVar.Value;
                    break;

                default:
                    string logMessage = $"{old.GetType().Name} isn't one of the types " + 
                    "NumberMuscariable replaces.";
                    throw new System.ArgumentException(logMessage, nameof(old));
            }

            var number = new NumberMuscariable
            {
                Key = old.Key,
                ItemId = old.ItemId,
                Scope = scope,
                WholeNumsOnly = wholeNumsOnly
            };
            number.Init(start); // Sets the start value, and the current one along with it
            number.Value = current;
            return number;
        }

        /// <summary>
        /// Keeps the dimension the old type had, and pads Vector2s and Vector3s with zeroes the
        /// way VectorMuscariable does.
        /// </summary>
        private static VectorMuscariable ToVector(Muscariable old, AccessScope scope)
        {
            Vector4 start, current;
            VectorDimension dimension;
            switch (old)
            {
                case VectorTwoMuscariable twoVar:
                    start = new Vector4(twoVar.StartValue.x, twoVar.StartValue.y, 0f, 0f);
                    current = new Vector4(twoVar.Value.x, twoVar.Value.y, 0f, 0f);
                    dimension = VectorDimension.TwoD;
                    break;

                case VectorThreeMuscariable threeVar:
                    start = new Vector4(threeVar.StartValue.x, threeVar.StartValue.y,
                        threeVar.StartValue.z, 0f);
                    current = new Vector4(threeVar.Value.x, threeVar.Value.y, threeVar.Value.z, 0f);
                    dimension = VectorDimension.ThreeD;
                    break;

                case VectorFourMuscariable fourVar:
                    start = fourVar.StartValue;
                    current = fourVar.Value;
                    dimension = VectorDimension.FourD;
                    break;

                default:
                    string logMessage = $"{old.GetType().Name} isn't one of the types VectorMuscariable replaces.";
                    throw new System.ArgumentException(logMessage, nameof(old));
            }

            var vector = new VectorMuscariable
            {
                Key = old.Key,
                ItemId = old.ItemId,
                Scope = scope,
                Dimension = dimension
            };
            vector.Init(start); // Sets the start value, and the current one along with it
            vector.Value = current;
            return vector;
        }

        /// <summary>
        /// A plain cast would turn a float like 0.4 into 0.4000000059604645, since that's the
        /// double closest to the float's exact binary value. Going through the float's shortest
        /// round-trip text gives the number the user actually typed.
        /// </summary>
        private static double FloatToDouble(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return value;
            }

            string valueStr = value.ToString("R", CultureInfo.InvariantCulture);
            return double.Parse(valueStr, CultureInfo.InvariantCulture);
        }

        // An instance or variant can't replace the variables it inherits without turning
        // each into an override, so those are left for the prefab they come from. Overrides
        // of their values are carried over when that prefab is migrated (see Hyphration's
        // InstanceOverrideCarrier).
        private static List<Muscariable> WithoutInherited(Flowchart flowchart,
            List<Muscariable> candidates, bool warn, List<Migration> migrations = null)
        {
            if (candidates.Count == 0)
            {
                return candidates;
            }

            var manager = flowchart.GetComponent<VariableManagerComponent>();
            if (manager == null || !PrefabUtility.IsPartOfPrefabInstance(manager) ||
                PrefabUtility.IsAddedComponentOverride(manager))
            {
                return candidates;
            }

            VariableManagerComponent source = PrefabUtility.GetCorrespondingObjectFromSource(manager);
            if (source == null)
            {
                return candidates;
            }

            var inherited = new HashSet<(byte id, System.Type type)>();
            SerializedProperty list = new SerializedObject(source)
                .FindProperty("_variableManager._muscariables");
            for (int i = 0; list != null && i < list.arraySize; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                if (element.managedReferenceValue is Muscariable variable)
                {
                    var pair = (variable.ItemId, variable.GetType());
                    inherited.Add(pair);
                }
            }

            var own = new List<Muscariable>(candidates.Count);
            var skipped = new List<string>();
            string pathToSource = AssetDatabase.GetAssetPath(source);
            foreach (Muscariable candidateEl in candidates)
            {
                Type candidateType = candidateEl.GetType();
                var idTypePair = (candidateEl.ItemId, candidateType);
                bool shouldSkip = inherited.Contains(idTypePair);

                if (shouldSkip)
                {
                    skipped.Add(candidateEl.Key);
                    if (warn)
                    {
                        var skipInfo = new Migration
                        {
                            Key = candidateEl.Key,
                            FromType = candidateEl.GetType().Name,
                            Source = flowchart.name,
                            SkipReason = "Inherited, so it has to be migrated in " +
                                $"'{pathToSource}'"
                        };
                        migrations?.Add(skipInfo);
                    }
                }
                else
                {
                    own.Add(candidateEl);
                }
            }

            if (warn && skipped.Count > 0)
            {
                string allSkipped = string.Join(", ", skipped);
                string logMessage = $"Skipped {skipped.Count} inherited variable(s) on " +
                    $"'{flowchart.name}' ({allSkipped}): they have to be " +
                    $"migrated in '{pathToSource}'.";
                Debug.LogWarning(logMessage, flowchart);
            }

            return own;
        }

        // Compared as the types they'd end up as, since the existing one may not have been
        // superseded yet
        private static Muscariable FindEquivalent(IReadOnlyList<IVariable> variables,
            Muscariable candidate)
        {
            for (int i = 0; i < variables.Count; i++)
            {
                IVariable currentVar = variables[i];
                Muscariable existing = currentVar as Muscariable;
                bool isMuscari = existing != null;
                bool sameKey = isMuscari && string.Equals(existing.Key, candidate.Key,
                    System.StringComparison.OrdinalIgnoreCase);
                bool sameScope = isMuscari && existing.Scope == candidate.Scope;
                if (!isMuscari || !sameKey || !sameScope)
                {
                    continue;
                }

                Muscariable comparable = IsSuperseded(existing, Kinds.All) ?
                    Supersede(existing, existing.Scope) :
                    existing;
                bool sameType = comparable.GetType() == candidate.GetType();
                bool sameValue = Equals(comparable.BoxedValue, candidate.BoxedValue);
                if (sameType && sameValue)
                {
                    return existing;
                }
            }

            return null;
        }

        /// <summary>
        /// Points every variable reference on the Flowchart that used the removed component's
        /// ID at the Muscariable that took its place.
        /// </summary>
        private static void RedirectReferences(Flowchart flowchart, byte oldId, byte newId,
            bool recordUndo)
        {
            IList<Component> componentsToCheck = flowchart.GetComponentsInChildren<Component>(true);
            foreach (Component component in componentsToCheck)
            {
                if (component == null)
                {
                    continue;
                }

                var serialized = new SerializedObject(component);
                bool changed = false;
                SerializedProperty property = serialized.GetIterator();
                while (property.Next(true))
                {
                    bool isRefProperty = property.propertyType == SerializedPropertyType.Generic &&
                        property.type == nameof(VariableReference);
                    if (!isRefProperty)
                    {
                        continue;
                    }

                    SerializedProperty id = property.FindPropertyRelative("_itemId");
                    SerializedProperty owner = property.FindPropertyRelative("_owningSource");
                    bool validProps = id != null && owner != null;
                    if (validProps && id.intValue == oldId &&
                        owner.objectReferenceValue == flowchart)
                    {
                        id.intValue = newId;
                        changed = true;
                    }
                }

                if (!changed)
                {
                    continue;
                }

                if (recordUndo)
                {
                    serialized.ApplyModifiedProperties();
                }
                else
                {
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static List<Muscariable> CollectSuperseded(IReadOnlyList<IVariable> variables,
            Kinds kinds)
        {
            var results = new List<Muscariable>();
            for (int i = 0; i < variables.Count; i++)
            {
                var current = variables[i];
                if (IsSuperseded(current, kinds))
                {
                    results.Add((Muscariable)current);
                }
            }
            return results;
        }

    }
}
