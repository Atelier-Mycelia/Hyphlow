using AtMycelia.Hyphlow.EditorExt;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// Migrating a prefab replaces its legacy handlers and old variables with new data, which
    /// leaves whatever instances had overridden on the old ones pointing at nothing. This
    /// records those values before the prefabs are touched, and writes them onto the new data
    /// afterwards.
    ///
    /// To find them, an unlinked copy of each instance and one of its source are run through
    /// the same steps as a real migration. Where the two results differ is what the instance
    /// has to keep, so no conversion has to be described a second time here.
    /// </summary>
    internal sealed class InstanceOverrideCarrier
    {
        /// <summary>
        /// What <see cref="HyphrationMigration.Kind"/> says for carried values.
        /// </summary>
        public const string MigrationKind = "Instance override of";

        private const string HyphandlerField = "_hyphandler";
        private const string LegacyHandlerField = "_legacyEventHandler";
        private const string VariablesPath = "_variableManager._muscariables";
        private const string VariableSlotPrefix = VariablesPath + ".Array.data[";

        /// <summary>
        /// For the given prefabs, which are about to be migrated.
        /// </summary>
        public InstanceOverrideCarrier(IReadOnlyCollection<string> prefabPaths)
        {
            _wanted = new HashSet<string>(prefabPaths);
        }

        private readonly HashSet<string> _wanted;
        private readonly List<AssetPlan> _plans = new List<AssetPlan>();
        private readonly List<string> _problems = new List<string>();

        public bool HasSomethingToReport => _plans.Count > 0 || _problems.Count > 0;

        /// <summary>
        /// Whether there are values to write back once the prefabs are migrated. Until they
        /// are, stopping would leave the instances without them.
        /// </summary>
        public bool HasValuesToCarry => _plans.Count > 0;

        /// <summary>
        /// What can't be carried over, found while looking.
        /// </summary>
        public IReadOnlyList<string> Problems => _problems;

        #region Recorded data

        private sealed class AssetPlan
        {
            public string Path;
            public bool IsScene;
            public readonly List<FlowchartPlan> Flowcharts = new List<FlowchartPlan>();
        }

        private sealed class FlowchartPlan
        {
            public int Root;
            public int[] ChildPath;
            public string Name;
            public readonly List<ItemPlan> Items = new List<ItemPlan>();

            // What the instance had, so that losing one can't go unnoticed
            public List<byte> VariableIds;

            // Only for a variable list that has to be rebuilt: what it held, in order
            public List<SlotPlan> Slots;
            public readonly HashSet<byte> SourceListIds = new HashSet<byte>();
            public readonly HashSet<long> OwnReferenceIds = new HashSet<long>();
            public readonly List<string> Prefabs = new List<string>();
            public string CannotRebuild;
            public bool RemovedSlots;
        }

        private sealed class SlotPlan
        {
            public byte Id;

            // Null for the prefab's own variable, which the rebuilt list just points at
            public ItemPlan Own;
        }

        // A Block's Hyphandler or a variable that has to differ from what the source will hold
        private sealed class ItemPlan
        {
            public bool IsVariable;
            public byte Id;
            public string Label;

            // Null when the instance has to end up without one
            public Type Type;
            public List<Leaf> Leaves;
        }

        // One saved value, with its path relative to the Hyphandler or variable
        private sealed class Leaf
        {
            public string Path;
            public bool IsManagedType;
            public bool IsObject;
            public object Value;

            public bool IsInheritedFrom(Leaf source)
            {
                if (source == null || IsManagedType != source.IsManagedType ||
                    IsObject != source.IsObject)
                {
                    return false;
                }

                return IsObject ?
                    Inherits((UnityObj)Value, (UnityObj)source.Value) :
                    Equals(Value, source.Value);
            }

            // An instance's object and the prefab object it comes from are the same value
            private static bool Inherits(UnityObj mine, UnityObj theirs)
            {
                if (mine == theirs)
                {
                    return true;
                }

                if (mine == null || theirs == null)
                {
                    return false;
                }

                for (UnityObj current = PrefabUtility.GetCorrespondingObjectFromSource(mine);
                    current != null;
                    current = PrefabUtility.GetCorrespondingObjectFromSource(current))
                {
                    if (current == theirs)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        // An object in the asset being changed, described so it can be found again once
        // that asset has been closed and reopened
        private sealed class LocalRef
        {
            public int Root;
            public int[] ChildPath;
            public Type ComponentType;
            public int ComponentIndex;
        }

        #endregion

        /// <summary>
        /// The scenes and prefabs in the project that use any of the given prefabs, whether
        /// directly or through other prefabs. Bases come before what builds on them.
        /// </summary>
        public static List<string> FindDependents(IReadOnlyCollection<string> prefabPaths)
        {
            var found = new List<(string path, int dependencyCount)>();
            if (prefabPaths.Count == 0)
            {
                return new List<string>();
            }

            var wanted = new HashSet<string>(prefabPaths);
            string[] guids = AssetDatabase.FindAssets("t:Scene t:Prefab", new[] { "Assets" });
            foreach (string path in guids.Select(AssetDatabase.GUIDToAssetPath).Distinct())
            {
                string[] dependencies = AssetDatabase.GetDependencies(path, true);
                if (dependencies.Any(other => other != path && wanted.Contains(other)))
                {
                    found.Add((path, dependencies.Length));
                }
            }

            return found.OrderBy(entry => entry.dependencyCount)
                .Select(entry => entry.path)
                .ToList();
        }

        #region Capture

        /// <summary>
        /// Records what the given dependent (from <see cref="FindDependents"/>) overrides.
        /// Call for each of them before any of the prefabs get migrated.
        /// </summary>
        public void Capture(string dependentPath)
        {
            var plan = new AssetPlan
            {
                Path = dependentPath,
                IsScene = dependentPath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
            };

            try
            {
                OpenFor(plan, roots =>
                {
                    for (int i = 0; i < roots.Length; i++)
                    {
                        foreach (Flowchart flowchart in roots[i].GetComponentsInChildren<Flowchart>(true))
                        {
                            CaptureFlowchart(plan, roots, i, flowchart, _wanted);
                        }
                    }

                    return false;
                });
            }
            catch (Exception e)
            {
                _problems.Add($"'{dependentPath}' couldn't be checked for overrides: {e.Message}");
            }

            if (plan.Flowcharts.Count > 0)
            {
                _plans.Add(plan);
            }
        }

        // The callback gets the asset's root objects, and says whether it changed anything
        private static void OpenFor(AssetPlan plan, Func<GameObject[], bool> use)
        {
            if (!plan.IsScene)
            {
                PrefabEditing.Edit(plan.Path, contents => use(new[] { contents }));
                return;
            }

            Scene scene = SceneManager.GetSceneByPath(plan.Path);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            // Saving it would also save the edits the user chose not to save
            if (!openedHere && scene.isDirty)
            {
                throw new InvalidOperationException("it's open with unsaved changes. " +
                    "Save or close it first.");
            }

            if (openedHere)
            {
                scene = EditorSceneManager.OpenScene(plan.Path, OpenSceneMode.Additive);
            }

            try
            {
                if (use(scene.GetRootGameObjects()))
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                    {
                        throw new InvalidOperationException($"Couldn't save '{plan.Path}'.");
                    }
                }
            }
            finally
            {
                if (openedHere)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private void CaptureFlowchart(AssetPlan asset, GameObject[] roots, int rootIndex,
            Flowchart flowchart, HashSet<string> wanted)
        {
            Flowchart source = PrefabUtility.GetCorrespondingObjectFromSource(flowchart);
            if (source == null || !PrefabsAmong(source, wanted).Any())
            {
                return;
            }

            var plan = new FlowchartPlan
            {
                Root = rootIndex,
                ChildPath = ChildPathOf(flowchart.transform, roots[rootIndex].transform),
                Name = flowchart.name,
                VariableIds = VariablesById(flowchart).Keys.ToList()
            };
            plan.Prefabs.AddRange(PrefabsAmong(source, wanted));

            HashSet<byte> blocksWithOwnHandler = BlocksWithOwnHandler(asset.Path, flowchart);
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                Flowchart ofInstance = ConvertedCopy(flowchart, preview);
                Flowchart ofSource = ConvertedCopy(source, preview);
                var mine = new Side(ofInstance.transform, flowchart.transform);
                var theirs = new Side(ofSource.transform, source.transform);
                CompareHandlers(ofInstance, mine, ofSource, theirs, blocksWithOwnHandler, plan);
                CompareVariables(ofInstance, mine, ofSource, theirs, plan);
                if (HasStaleSlots(flowchart, source, ofSource))
                {
                    CaptureList(flowchart, source, ofInstance, mine, plan);
                }

                // While the asset is still open, since its objects don't outlive it
                IEnumerable<ItemPlan> own = plan.Slots?.Where(slot => slot.Own != null)
                    .Select(slot => slot.Own) ?? Enumerable.Empty<ItemPlan>();
                foreach (Leaf leaf in plan.Items.Concat(own).SelectMany(item => item.Leaves))
                {
                    if (leaf.IsObject)
                    {
                        leaf.Value = Persist((UnityObj)leaf.Value, roots);
                    }
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            if (plan.Items.Count > 0 || plan.Slots != null)
            {
                asset.Flowcharts.Add(plan);
            }
        }

        // Which hierarchy a converted copy was made from
        private readonly struct Side
        {
            public Side(Transform copy, Transform original)
            {
                Copy = copy;
                Original = original;
            }

            public readonly Transform Copy;
            public readonly Transform Original;
        }

        // A list slot overridden with one of the prefab's own references is left pointing
        // at nothing once migrating gives that variable a new one
        private static bool HasStaleSlots(Flowchart flowchart, Flowchart source,
            Flowchart ofSource)
        {
            var manager = flowchart.GetComponent<VariableManagerComponent>();
            var sourceManager = source.GetComponent<VariableManagerComponent>();
            if (manager == null || sourceManager == null)
            {
                return false;
            }

            Dictionary<byte, SerializedProperty> migrated = VariablesById(ofSource);
            var replaced = new HashSet<long>();
            foreach (KeyValuePair<byte, SerializedProperty> pair in VariablesById(source))
            {
                if (!migrated.TryGetValue(pair.Key, out SerializedProperty after) ||
                    after.managedReferenceValue.GetType() !=
                        pair.Value.managedReferenceValue.GetType())
                {
                    replaced.Add(pair.Value.managedReferenceId);
                }
            }

            PropertyModification[] modifications =
                PrefabUtility.GetPropertyModifications(manager);
            return modifications != null && modifications.Any(modification =>
                modification.target == sourceManager &&
                IsSlot(modification.propertyPath) &&
                long.TryParse(modification.value, out long id) && replaced.Contains(id));
        }

        private static bool IsSlot(string propertyPath)
        {
            return propertyPath.StartsWith(VariableSlotPrefix, StringComparison.Ordinal) &&
                propertyPath.IndexOf(']') == propertyPath.Length - 1;
        }

        // Slot overrides go by position, so removing only the stale ones would shuffle the
        // list. All of it gets recorded instead, to be put back together afterwards.
        private static void CaptureList(Flowchart flowchart, Flowchart source,
            Flowchart ofInstance, Side mine, FlowchartPlan plan)
        {
            var inherited = new HashSet<long>();
            foreach (KeyValuePair<byte, SerializedProperty> pair in VariablesById(source))
            {
                inherited.Add(pair.Value.managedReferenceId);
                plan.SourceListIds.Add(pair.Key);
            }

            Dictionary<byte, SerializedProperty> converted = VariablesById(ofInstance);
            plan.Slots = new List<SlotPlan>();
            foreach (KeyValuePair<byte, SerializedProperty> pair in VariablesById(flowchart))
            {
                var slot = new SlotPlan { Id = pair.Key };
                long referenceId = pair.Value.managedReferenceId;
                if (!inherited.Contains(referenceId))
                {
                    plan.OwnReferenceIds.Add(referenceId);
                    if (!converted.TryGetValue(pair.Key, out SerializedProperty after))
                    {
                        plan.CannotRebuild = $"the variable with ID {pair.Key} can't be converted";
                        continue;
                    }

                    slot.Own = new ItemPlan
                    {
                        Type = after.managedReferenceValue.GetType(),
                        Leaves = ReadLeaves(after, mine)
                    };
                }

                plan.Slots.Add(slot);
            }

            // The rebuilt list covers these, so there's nothing separate to write for them
            var prefabs = new HashSet<byte>(plan.Slots.Where(slot => slot.Own == null)
                .Select(slot => slot.Id));
            plan.Items.RemoveAll(item => item.IsVariable && !prefabs.Contains(item.Id));
        }

        private static IEnumerable<string> PrefabsAmong(Flowchart source, HashSet<string> wanted)
        {
            for (Flowchart current = source; current != null;
                current = PrefabUtility.GetCorrespondingObjectFromSource(current))
            {
                string path = AssetDatabase.GetAssetPath(current);
                if (wanted.Contains(path))
                {
                    yield return path;
                }
            }
        }

        // A legacy handler the instance added itself isn't replaced by migrating the source,
        // so there's no new data to carry it onto
        private HashSet<byte> BlocksWithOwnHandler(string assetPath, Flowchart flowchart)
        {
            var results = new HashSet<byte>();
            foreach (Block block in flowchart.GetComponents<Block>())
            {
                if (block.EventHandler is EventHandler legacy &&
                    PrefabUtility.IsAddedComponentOverride(legacy))
                {
                    results.Add(block.ItemId);
                    _problems.Add($"'{assetPath}': Block '{block.BlockName}' on " +
                        $"'{flowchart.name}' has a legacy handler of its own, which stays " +
                        "alongside the prefab's new one.");
                }
            }

            return results;
        }

        private static Flowchart ConvertedCopy(Flowchart original, Scene preview)
        {
            GameObject copy = UnityObj.Instantiate(original.gameObject);
            copy.transform.SetParent(null, false);
            SceneManager.MoveGameObjectToScene(copy, preview);
            Flowchart flowchart = copy.GetComponent<Flowchart>();
            HyphrationMigrators.Migrate(flowchart, new HyphrationLogEntry());
            return flowchart;
        }

        private static void CompareHandlers(Flowchart ofInstance, Side mine,
            Flowchart ofSource, Side theirs, HashSet<byte> skip, FlowchartPlan plan)
        {
            var sourceBlocks = new Dictionary<byte, Block>();
            foreach (Block block in ofSource.GetComponents<Block>())
            {
                sourceBlocks[block.ItemId] = block;
            }

            foreach (Block block in ofInstance.GetComponents<Block>())
            {
                if (skip.Contains(block.ItemId) ||
                    !sourceBlocks.TryGetValue(block.ItemId, out Block counterpart))
                {
                    continue;
                }

                SerializedProperty own = new SerializedObject(block).FindProperty(HyphandlerField);
                SerializedProperty inherited =
                    new SerializedObject(counterpart).FindProperty(HyphandlerField);
                ItemPlan item = Compare(own, mine, inherited, theirs);
                if (item != null)
                {
                    item.Id = block.ItemId;
                    item.Label = $"Block '{block.BlockName}'";
                    plan.Items.Add(item);
                }
            }
        }

        private static void CompareVariables(Flowchart ofInstance, Side mine,
            Flowchart ofSource, Side theirs, FlowchartPlan plan)
        {
            Dictionary<byte, SerializedProperty> ownById = VariablesById(ofInstance);
            Dictionary<byte, SerializedProperty> inheritedById = VariablesById(ofSource);

            foreach (byte id in ownById.Keys.Union(inheritedById.Keys))
            {
                ownById.TryGetValue(id, out SerializedProperty own);
                inheritedById.TryGetValue(id, out SerializedProperty inherited);
                ItemPlan item = Compare(own, mine, inherited, theirs);
                if (item != null)
                {
                    var variable = (Muscariable)(own ?? inherited).managedReferenceValue;
                    item.IsVariable = true;
                    item.Id = id;
                    item.Label = $"variable '{variable.Key}'";
                    plan.Items.Add(item);
                }
            }
        }

        private static Dictionary<byte, SerializedProperty> VariablesById(Flowchart flowchart)
        {
            var results = new Dictionary<byte, SerializedProperty>();
            var manager = flowchart.GetComponent<VariableManagerComponent>();
            if (manager == null)
            {
                return results;
            }

            SerializedProperty list = new SerializedObject(manager).FindProperty(VariablesPath);
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                if (element.managedReferenceValue is Muscariable variable)
                {
                    results[variable.ItemId] = element;
                }
            }

            return results;
        }

        // Null when both come out the same
        private static ItemPlan Compare(SerializedProperty own, Side mine,
            SerializedProperty inherited, Side theirs)
        {
            Type myType = own?.managedReferenceValue?.GetType();
            Type theirType = inherited?.managedReferenceValue?.GetType();
            if (myType == null)
            {
                return theirType == null ?
                    null :
                    new ItemPlan { Leaves = new List<Leaf>() };
            }

            List<Leaf> myLeaves = ReadLeaves(own, mine);
            if (myType == theirType)
            {
                Dictionary<string, Leaf> others = ReadLeaves(inherited, theirs)
                    .ToDictionary(leaf => leaf.Path);
                myLeaves.RemoveAll(leaf =>
                    others.TryGetValue(leaf.Path, out Leaf other) && leaf.IsInheritedFrom(other));
                if (myLeaves.Count == 0)
                {
                    return null;
                }
            }

            return new ItemPlan { Type = myType, Leaves = myLeaves };
        }

        // In serialization order, so sizes and managed types come before what's inside them
        private static List<Leaf> ReadLeaves(SerializedProperty item, Side side)
        {
            var leaves = new List<Leaf>();
            SerializedProperty current = item.Copy();
            int itemDepth = item.depth;
            int prefixLength = item.propertyPath.Length + 1;
            bool enter = true;

            // By depth, since GetEndProperty can be past hidden fields that follow the item
            while (current.Next(enter) && current.depth > itemDepth)
            {
                var leaf = new Leaf { Path = current.propertyPath.Substring(prefixLength) };
                enter = false;
                switch (current.propertyType)
                {
                    case SerializedPropertyType.Generic:
                        enter = true;
                        continue;
                    case SerializedPropertyType.ManagedReference:
                        enter = true;
                        leaf.IsManagedType = true;
                        leaf.Value = current.managedReferenceValue?.GetType();
                        break;
                    case SerializedPropertyType.ObjectReference:
                        leaf.IsObject = true;
                        leaf.Value = ToOriginal(current.objectReferenceValue, side);
                        break;
                    default:
                        leaf.Value = current.boxedValue;
                        break;
                }

                leaves.Add(leaf);
            }

            return leaves;
        }

        // References within the copy stand for the matching objects of what was copied
        private static UnityObj ToOriginal(UnityObj target, Side side)
        {
            LocalRef local = Describe(target, side.Copy);
            return local == null ?
                target :
                Find(local, side.Original);
        }

        private static object Persist(UnityObj target, GameObject[] roots)
        {
            for (int i = 0; i < roots.Length; i++)
            {
                LocalRef local = Describe(target, roots[i].transform);
                if (local != null)
                {
                    local.Root = i;
                    return local;
                }
            }

            // An asset, which stays around
            return target;
        }

        // Null when the target isn't part of the root's hierarchy
        private static LocalRef Describe(UnityObj target, Transform root)
        {
            var component = target as Component;
            GameObject holder = component != null ?
                component.gameObject :
                target as GameObject;
            if (holder == null || !holder.transform.IsChildOf(root))
            {
                return null;
            }

            return new LocalRef
            {
                ChildPath = ChildPathOf(holder.transform, root),
                ComponentType = component != null ? component.GetType() : null,
                ComponentIndex = component != null ?
                    Array.IndexOf(holder.GetComponents(component.GetType()), component) :
                    0
            };
        }

        private static UnityObj Find(LocalRef local, Transform root)
        {
            Transform holder = Follow(root, local.ChildPath);
            if (holder == null)
            {
                return null;
            }

            if (local.ComponentType == null)
            {
                return holder.gameObject;
            }

            Component[] components = holder.GetComponents(local.ComponentType);
            return local.ComponentIndex >= 0 && local.ComponentIndex < components.Length ?
                components[local.ComponentIndex] :
                null;
        }

        private static int[] ChildPathOf(Transform target, Transform root)
        {
            var path = new List<int>();
            for (Transform current = target; current != root; current = current.parent)
            {
                path.Insert(0, current.GetSiblingIndex());
            }

            return path.ToArray();
        }

        #endregion

        /// <summary>
        /// For asking the user before anything is changed.
        /// </summary>
        public string Summarize()
        {
            const int maxLines = 12;
            var lines = new List<string>();
            foreach (AssetPlan plan in _plans)
            {
                int count = plan.Flowcharts.Sum(flowchart =>
                    flowchart.Items.Count + (flowchart.Slots != null ? 1 : 0));
                lines.Add($"{plan.Path} ({count} to keep)");
            }

            var summary = new StringBuilder();
            if (lines.Count > 0)
            {
                summary.AppendLine("These use the prefabs being migrated and override what " +
                    "gets replaced. They'll be changed and saved to keep their values:");
                AppendCapped(summary, lines, maxLines);
            }

            if (_problems.Count > 0)
            {
                summary.AppendLine("\nCan't be carried over:");
                AppendCapped(summary, _problems, maxLines);
            }

            return summary.ToString();

            static void AppendCapped(StringBuilder to, IReadOnlyList<string> items, int max)
            {
                for (int i = 0; i < items.Count && i < max; i++)
                {
                    to.AppendLine($"- {items[i]}");
                }

                if (items.Count > max)
                {
                    to.AppendLine($"...and {items.Count - max} more (see the Console).");
                }
            }
        }

        #region Apply

        /// <summary>
        /// Call once the user has agreed, before anything is changed. Returns the prefabs
        /// that mustn't be migrated, with why: their instances' variable lists couldn't be
        /// kept. What would've been carried for those is dropped, as they stay as they are.
        /// </summary>
        public Dictionary<string, string> FindBlocked()
        {
            var blocked = new Dictionary<string, string>();
            foreach (AssetPlan plan in _plans)
            {
                foreach (FlowchartPlan flowchart in plan.Flowcharts.Where(f => f.Slots != null))
                {
                    string reason = IsReadOnly(plan.Path) ?
                        "it's read-only" :
                        flowchart.CannotRebuild;
                    if (reason != null)
                    {
                        Block(flowchart, $"the variable list of '{flowchart.Name}' in " +
                            $"'{plan.Path}' couldn't be kept: {reason}");
                    }
                }
            }

            // Nothing will change for these, so there's nothing to carry either
            foreach (AssetPlan plan in _plans)
            {
                plan.Flowcharts.RemoveAll(flowchart => flowchart.Prefabs.Any(blocked.ContainsKey));
            }
            _plans.RemoveAll(plan => plan.Flowcharts.Count == 0);
            return blocked;

            void Block(FlowchartPlan flowchart, string why)
            {
                foreach (string prefab in flowchart.Prefabs)
                {
                    blocked[prefab] = why;
                }
            }

            static bool IsReadOnly(string path)
            {
                return (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0;
            }
        }

        /// <summary>
        /// The scenes and prefabs whose instances have variable list overrides to take off
        /// (see <see cref="RemoveListOverrides(string)"/>), to be rebuilt once the prefabs
        /// are migrated.
        /// </summary>
        public List<string> AssetsWithListOverrides()
        {
            return _plans.Where(plan => plan.Flowcharts.Any(flowchart => flowchart.Slots != null))
                .Select(plan => plan.Path)
                .ToList();
        }

        /// <summary>
        /// Call for each of <see cref="AssetsWithListOverrides"/>, after
        /// <see cref="FindBlocked"/> and before the prefabs are migrated.
        /// </summary>
        public void RemoveListOverrides(string assetPath)
        {
            AssetPlan plan = _plans.Find(candidate => candidate.Path == assetPath);
            if (plan == null)
            {
                return;
            }

            try
            {
                OpenFor(plan, roots =>
                {
                    bool changed = false;
                    foreach (FlowchartPlan flowchartPlan in plan.Flowcharts)
                    {
                        Flowchart flowchart = FindFlowchart(roots, flowchartPlan);
                        if (flowchart != null && flowchartPlan.Slots != null)
                        {
                            flowchartPlan.RemovedSlots =
                                RemoveListOverrides(flowchart, flowchartPlan);
                            changed |= flowchartPlan.RemovedSlots;
                        }
                    }

                    return changed;
                });
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                _problems.Add($"'{plan.Path}' may lose variables: {e.Message}");
            }
        }

        private static Flowchart FindFlowchart(GameObject[] roots, FlowchartPlan plan)
        {
            Transform holder = plan.Root < roots.Length ?
                Follow(roots[plan.Root].transform, plan.ChildPath) :
                null;
            return holder != null ?
                holder.GetComponent<Flowchart>() :
                null;
        }

        /// <summary>
        /// The scenes and prefabs to call <see cref="Apply"/> for, once the prefabs are
        /// migrated.
        /// </summary>
        public List<string> AssetsToApplyTo()
        {
            return _plans.Select(plan => plan.Path).ToList();
        }

        /// <summary>
        /// Writes the values the given asset's instances had back onto the migrated data.
        /// Returns its log entry.
        /// </summary>
        public HyphrationLogEntry Apply(string assetPath)
        {
            AssetPlan plan = _plans.Find(candidate => candidate.Path == assetPath);
            bool isScene = assetPath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase);
            HyphrationLogEntry entry = NewEntry(
                System.IO.Path.GetFileNameWithoutExtension(assetPath), assetPath, isScene);
            if (plan == null)
            {
                return entry;
            }

            var failures = new List<string>();
            try
            {
                OpenFor(plan, roots => ApplyTo(roots, plan, entry.Migrations, failures));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                failures.Add(e.Message);
            }

            if (failures.Count > 0)
            {
                entry.Succeeded = false;
                entry.FailureMessage = "Some overrides weren't kept: " +
                    string.Join("; ", failures);
            }

            return entry;
        }

        /// <summary>
        /// One failed entry for each problem found along the way, for the log.
        /// </summary>
        public List<HyphrationLogEntry> ProblemEntries()
        {
            var entries = new List<HyphrationLogEntry>();
            foreach (string problem in _problems)
            {
                HyphrationLogEntry entry = NewEntry("Instance overrides", string.Empty, false);
                entry.Succeeded = false;
                entry.FailureMessage = problem;
                entries.Add(entry);
            }

            return entries;
        }

        private static HyphrationLogEntry NewEntry(string name, string path, bool isScene)
        {
            return new HyphrationLogEntry
            {
                Kind = isScene ?
                    HyphrationTargetKind.Scene :
                    HyphrationTargetKind.Prefab,
                DisplayName = name,
                Path = path
            };
        }

        private static bool ApplyTo(GameObject[] roots, AssetPlan plan,
            List<HyphrationMigration> kept, List<string> failures)
        {
            bool changed = false;
            foreach (FlowchartPlan flowchartPlan in plan.Flowcharts)
            {
                Flowchart flowchart = FindFlowchart(roots, flowchartPlan);
                if (flowchart == null)
                {
                    failures.Add($"Flowchart '{flowchartPlan.Name}' wasn't found again");
                    continue;
                }

                // Ahead of the items, which write onto what the list holds
                if (flowchartPlan.RemovedSlots)
                {
                    changed = true;
                    string failure = RebuildList(flowchart, flowchartPlan, roots);
                    if (failure != null)
                    {
                        failures.Add($"variable list on '{flowchartPlan.Name}' {failure}");
                    }
                    else
                    {
                        kept.Add(new HyphrationMigration
                        {
                            Key = "variable list",
                            Kind = MigrationKind,
                            FromType = "overridden",
                            ToType = "rebuilt",
                            Source = flowchartPlan.Name
                        });
                    }
                }

                foreach (ItemPlan item in flowchartPlan.Items)
                {
                    string failure = item.IsVariable ?
                        ApplyVariable(flowchart, item, roots) :
                        ApplyHandler(flowchart, item, roots);
                    if (failure != null)
                    {
                        failures.Add($"{item.Label} on '{flowchartPlan.Name}' {failure}");
                        continue;
                    }

                    changed = true;
                    kept.Add(new HyphrationMigration
                    {
                        Key = item.Label,
                        Kind = MigrationKind,
                        FromType = "overridden",
                        ToType = KeptAs(item),
                        Source = flowchartPlan.Name
                    });
                }

                Dictionary<byte, SerializedProperty> now = VariablesById(flowchart);
                foreach (byte id in flowchartPlan.VariableIds.Where(id => !now.ContainsKey(id)))
                {
                    failures.Add($"the variable with ID {id} on '{flowchartPlan.Name}' is gone");
                }
            }

            return changed;
        }

        // An item without a type is one the instance doesn't have, and keeps not having
        private static string KeptAs(ItemPlan item)
        {
            if (item.Type != null)
            {
                return item.Type.Name;
            }

            return item.IsVariable ?
                "still removed" :
                "no handler";
        }

        private static bool RemoveListOverrides(Flowchart flowchart, FlowchartPlan plan)
        {
            var manager = flowchart.GetComponent<VariableManagerComponent>();
            VariableManagerComponent source =
                PrefabUtility.GetCorrespondingObjectFromSource(manager);
            GameObject instanceRoot =
                PrefabUtility.GetOutermostPrefabInstanceRoot(manager.gameObject);
            if (source == null || instanceRoot == null)
            {
                return false;
            }

            string[] ownPaths = plan.OwnReferenceIds
                .Select(id => $"managedReferences[{id}]")
                .ToArray();
            PropertyModification[] all = PrefabUtility.GetPropertyModifications(instanceRoot);
            PropertyModification[] remaining = all.Where(modification =>
                    modification.target != source || !BelongsToList(modification.propertyPath))
                .ToArray();
            if (remaining.Length == all.Length)
            {
                return false;
            }

            PrefabUtility.SetPropertyModifications(instanceRoot, remaining);
            return true;

            bool BelongsToList(string path)
            {
                return IsSlot(path) || path == VariablesPath + ".Array.size" ||
                    ownPaths.Any(own => path.StartsWith(own, StringComparison.Ordinal));
            }
        }

        private static string RebuildList(Flowchart flowchart, FlowchartPlan plan,
            GameObject[] roots)
        {
            var serialized = new SerializedObject(
                flowchart.GetComponent<VariableManagerComponent>());
            SerializedProperty list = serialized.FindProperty(VariablesPath);

            // What it holds now is what the migrated prefab gives it
            var fromPrefab = new Dictionary<byte, object>();
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).managedReferenceValue is Muscariable variable)
                {
                    fromPrefab[variable.ItemId] = variable;
                }
            }

            var missing = new List<byte>();
            var rebuilt = new List<(object value, ItemPlan own)>();
            foreach (SlotPlan slot in plan.Slots)
            {
                if (slot.Own != null)
                {
                    rebuilt.Add((Activator.CreateInstance(slot.Own.Type), slot.Own));
                }
                else if (fromPrefab.TryGetValue(slot.Id, out object variable))
                {
                    rebuilt.Add((variable, null));
                }
                else
                {
                    missing.Add(slot.Id);
                }
            }

            // Ones the prefab only now has in its list, having been legacy components before
            rebuilt.AddRange(fromPrefab
                .Where(pair => !plan.SourceListIds.Contains(pair.Key))
                .Select(pair => (pair.Value, (ItemPlan)null)));

            list.arraySize = rebuilt.Count;
            for (int i = 0; i < rebuilt.Count; i++)
            {
                list.GetArrayElementAtIndex(i).managedReferenceValue = rebuilt[i].value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            serialized.Update();

            var problems = missing.Select(id => $"lost the variable with ID {id}").ToList();
            for (int i = 0; i < rebuilt.Count; i++)
            {
                if (rebuilt[i].own == null)
                {
                    continue;
                }

                string failure = Write(serialized, $"{VariablesPath}.Array.data[{i}]", roots,
                    rebuilt[i].own);
                if (failure != null)
                {
                    problems.Add(failure);
                }
            }

            return problems.Count > 0 ?
                string.Join(", ", problems) :
                null;
        }

        private static Transform Follow(Transform root, int[] childPath)
        {
            Transform current = root;
            for (int i = 0; i < childPath.Length && current != null; i++)
            {
                current = childPath[i] < current.childCount ?
                    current.GetChild(childPath[i]) :
                    null;
            }

            return current;
        }

        // These return why the value couldn't be kept, or null if it was
        private static string ApplyHandler(Flowchart flowchart, ItemPlan item,
            GameObject[] roots)
        {
            Block block = flowchart.GetComponents<Block>()
                .FirstOrDefault(candidate => candidate.ItemId == item.Id);
            if (block == null)
            {
                return "wasn't found again";
            }

            var blockObject = new SerializedObject(block);
            // Writing a Hyphandler next to a legacy handler would make both of them run
            if (blockObject.FindProperty(LegacyHandlerField).objectReferenceValue != null)
            {
                return "still has a legacy handler";
            }

            return Write(blockObject, HyphandlerField, roots, item);
        }

        private static string ApplyVariable(Flowchart flowchart, ItemPlan item,
            GameObject[] roots)
        {
            if (item.Type == null)
            {
                return VariablesById(flowchart).ContainsKey(item.Id) ?
                    "was removed by the instance, but the prefab's is back" :
                    null;
            }

            if (!VariablesById(flowchart).TryGetValue(item.Id, out SerializedProperty element))
            {
                return "wasn't found again";
            }

            if (element.managedReferenceValue.GetType() != item.Type)
            {
                return $"isn't a {item.Type.Name}";
            }

            return Write(element.serializedObject, element.propertyPath, roots, item);
        }

        private static string Write(SerializedObject owner, string itemPath, GameObject[] roots,
            ItemPlan item)
        {
            SerializedProperty target = owner.FindProperty(itemPath);
            if (item.Type == null)
            {
                target.managedReferenceValue = null;
                owner.ApplyModifiedPropertiesWithoutUndo();
                return null;
            }

            if (target.managedReferenceValue?.GetType() != item.Type)
            {
                target.managedReferenceValue = Activator.CreateInstance(item.Type);
                Flush();
            }

            var missed = new List<string>();
            foreach (Leaf leaf in item.Leaves)
            {
                SerializedProperty property = owner.FindProperty($"{itemPath}.{leaf.Path}");
                if (property == null)
                {
                    missed.Add(leaf.Path);
                    continue;
                }

                if (leaf.IsManagedType)
                {
                    var type = (Type)leaf.Value;
                    if (property.managedReferenceValue?.GetType() != type)
                    {
                        property.managedReferenceValue = type != null ?
                            Activator.CreateInstance(type) :
                            null;
                        Flush();
                    }
                }
                else if (property.propertyType == SerializedPropertyType.ObjectReference)
                {
                    // Better to keep what the prefab has than to write nothing over it
                    if (TryResolve(leaf.Value, roots, out UnityObj resolved))
                    {
                        property.objectReferenceValue = resolved;
                    }
                    else
                    {
                        missed.Add(leaf.Path);
                    }
                }
                else if (property.propertyType == SerializedPropertyType.ArraySize)
                {
                    property.intValue = (int)leaf.Value;
                    Flush();
                }
                else
                {
                    property.boxedValue = leaf.Value;
                }
            }

            owner.ApplyModifiedPropertiesWithoutUndo();
            return missed.Count > 0 ?
                $"lost {string.Join(", ", missed)}" :
                null;

            // Later paths may only exist once what's been set so far has been applied
            void Flush()
            {
                owner.ApplyModifiedPropertiesWithoutUndo();
                owner.Update();
            }
        }

        // False when there was something to point at and it can't be found. An instance
        // that overrode a reference with nothing resolves fine, to nothing.
        private static bool TryResolve(object value, GameObject[] roots, out UnityObj result)
        {
            if (value is LocalRef local)
            {
                result = local.Root < roots.Length ?
                    Find(local, roots[local.Root].transform) :
                    null;
                return result != null;
            }

            result = value as UnityObj;
            return result != null || ReferenceEquals(value, null);
        }

        #endregion
    }
}
