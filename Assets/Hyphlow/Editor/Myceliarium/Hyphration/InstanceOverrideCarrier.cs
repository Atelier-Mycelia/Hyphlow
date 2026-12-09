using AtMycelia.Hyphlow.EditorExt;
using System;
using System.Collections.Generic;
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
        /// What <see cref="LegacyVariableConverter.Migration.Kind"/> says for carried values.
        /// </summary>
        public const string MigrationKind = "Instance override of";

        private const string HyphandlerField = "_hyphandler";
        private const string LegacyHandlerField = "_legacyEventHandler";
        private const string VariablesPath = "_variableManager._muscariables";

        private readonly List<AssetPlan> _plans = new List<AssetPlan>();
        private readonly List<string> _problems = new List<string>();

        public bool HasSomethingToReport => _plans.Count > 0 || _problems.Count > 0;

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
            public object Value;

            public bool SameAs(Leaf other)
            {
                return other != null && IsManagedType == other.IsManagedType &&
                    Equals(Value, other.Value);
            }
        }

        // An object inside the Flowchart's own hierarchy, described so it can be found again
        private sealed class LocalRef : IEquatable<LocalRef>
        {
            public int[] ChildPath;
            public Type ComponentType;
            public int ComponentIndex;

            public bool Equals(LocalRef other)
            {
                return other != null && ComponentType == other.ComponentType &&
                    ComponentIndex == other.ComponentIndex &&
                    ChildPath.SequenceEqual(other.ChildPath);
            }

            public override bool Equals(object obj) => Equals(obj as LocalRef);

            public override int GetHashCode() => ChildPath.Length ^ ComponentIndex;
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
        /// Call before any of the prefabs get migrated.
        /// </summary>
        public static InstanceOverrideCarrier Capture(IReadOnlyCollection<string> prefabPaths,
            IReadOnlyList<string> dependents)
        {
            var carrier = new InstanceOverrideCarrier();
            var wanted = new HashSet<string>(prefabPaths);
            for (int i = 0; i < dependents.Count; i++)
            {
                carrier.CaptureAsset(dependents[i], wanted);
            }

            return carrier;
        }

        private void CaptureAsset(string path, HashSet<string> wanted)
        {
            var plan = new AssetPlan
            {
                Path = path,
                IsScene = path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
            };

            try
            {
                OpenFor(plan, roots =>
                {
                    for (int i = 0; i < roots.Length; i++)
                    {
                        foreach (Flowchart flowchart in roots[i].GetComponentsInChildren<Flowchart>(true))
                        {
                            CaptureFlowchart(plan, i, roots[i].transform, flowchart, wanted);
                        }
                    }

                    return false;
                });
            }
            catch (Exception e)
            {
                _problems.Add($"'{path}' couldn't be checked for overrides: {e.Message}");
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
                GameObject contents = PrefabUtility.LoadPrefabContents(plan.Path);
                try
                {
                    if (use(new[] { contents }))
                    {
                        PrefabUtility.SaveAsPrefabAsset(contents, plan.Path, out bool saved);
                        if (!saved)
                        {
                            throw new InvalidOperationException($"Couldn't save '{plan.Path}'.");
                        }
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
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

        private void CaptureFlowchart(AssetPlan asset, int rootIndex, Transform root,
            Flowchart flowchart, HashSet<string> wanted)
        {
            Flowchart source = PrefabUtility.GetCorrespondingObjectFromSource(flowchart);
            if (source == null || !ComesFrom(source, wanted))
            {
                return;
            }

            var plan = new FlowchartPlan
            {
                Root = rootIndex,
                ChildPath = ChildPathOf(flowchart.transform, root),
                Name = flowchart.name
            };

            HashSet<byte> blocksWithOwnHandler = BlocksWithOwnHandler(asset.Path, flowchart);
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                Flowchart ofInstance = ConvertedCopy(flowchart, preview);
                Flowchart ofSource = ConvertedCopy(source, preview);
                CompareHandlers(ofInstance, ofSource, blocksWithOwnHandler, plan);
                CompareVariables(ofInstance, ofSource, plan);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }

            if (plan.Items.Count > 0)
            {
                asset.Flowcharts.Add(plan);
            }
        }

        private static bool ComesFrom(Flowchart source, HashSet<string> wanted)
        {
            for (Flowchart current = source; current != null;
                current = PrefabUtility.GetCorrespondingObjectFromSource(current))
            {
                if (wanted.Contains(AssetDatabase.GetAssetPath(current)))
                {
                    return true;
                }
            }

            return false;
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
            HyphrationSteps.MigrateFlowchart(flowchart, recordUndo: false,
                new List<LegacyVariableConverter.Migration>());
            return flowchart;
        }

        private static void CompareHandlers(Flowchart ofInstance, Flowchart ofSource,
            HashSet<byte> skip, FlowchartPlan plan)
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

                SerializedProperty mine = new SerializedObject(block).FindProperty(HyphandlerField);
                SerializedProperty theirs =
                    new SerializedObject(counterpart).FindProperty(HyphandlerField);
                ItemPlan item = Compare(mine, ofInstance.transform, theirs, ofSource.transform);
                if (item != null)
                {
                    item.Id = block.ItemId;
                    item.Label = $"Block '{block.BlockName}'";
                    plan.Items.Add(item);
                }
            }
        }

        private static void CompareVariables(Flowchart ofInstance, Flowchart ofSource,
            FlowchartPlan plan)
        {
            Dictionary<byte, SerializedProperty> mine = VariablesById(ofInstance);
            Dictionary<byte, SerializedProperty> theirs = VariablesById(ofSource);

            foreach (byte id in mine.Keys.Union(theirs.Keys))
            {
                mine.TryGetValue(id, out SerializedProperty own);
                theirs.TryGetValue(id, out SerializedProperty inherited);
                ItemPlan item = Compare(own, ofInstance.transform, inherited, ofSource.transform);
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
        private static ItemPlan Compare(SerializedProperty mine, Transform myRoot,
            SerializedProperty theirs, Transform theirRoot)
        {
            Type myType = mine?.managedReferenceValue?.GetType();
            Type theirType = theirs?.managedReferenceValue?.GetType();
            if (myType == null)
            {
                return theirType == null ?
                    null :
                    new ItemPlan { Leaves = new List<Leaf>() };
            }

            List<Leaf> myLeaves = ReadLeaves(mine, myRoot);
            if (myType == theirType)
            {
                Dictionary<string, Leaf> others = ReadLeaves(theirs, theirRoot)
                    .ToDictionary(leaf => leaf.Path);
                myLeaves.RemoveAll(leaf =>
                    others.TryGetValue(leaf.Path, out Leaf other) && leaf.SameAs(other));
                if (myLeaves.Count == 0)
                {
                    return null;
                }
            }

            return new ItemPlan { Type = myType, Leaves = myLeaves };
        }

        // In serialization order, so sizes and managed types come before what's inside them
        private static List<Leaf> ReadLeaves(SerializedProperty item, Transform root)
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
                        leaf.Value = Describe(current.objectReferenceValue, root);
                        break;
                    default:
                        leaf.Value = current.boxedValue;
                        break;
                }

                leaves.Add(leaf);
            }

            return leaves;
        }

        private static object Describe(UnityObj target, Transform root)
        {
            var component = target as Component;
            GameObject holder = component != null ?
                component.gameObject :
                target as GameObject;
            if (holder == null || !holder.transform.IsChildOf(root))
            {
                return target;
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
                int count = plan.Flowcharts.Sum(flowchart => flowchart.Items.Count);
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
        /// Call after the prefabs are migrated. Returns one log entry for each asset that
        /// had values to keep, plus one for each problem found while capturing.
        /// </summary>
        public List<HyphrationLogEntry> Apply()
        {
            var log = new List<HyphrationLogEntry>();
            foreach (string problem in _problems)
            {
                HyphrationLogEntry entry = NewEntry("Instance overrides", string.Empty, false);
                entry.Succeeded = false;
                entry.FailureMessage = problem;
                log.Add(entry);
            }

            foreach (AssetPlan plan in _plans)
            {
                HyphrationLogEntry entry = NewEntry(
                    System.IO.Path.GetFileNameWithoutExtension(plan.Path), plan.Path, plan.IsScene);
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

                log.Add(entry);
            }

            return log;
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
            List<LegacyVariableConverter.Migration> kept, List<string> failures)
        {
            bool changed = false;
            foreach (FlowchartPlan flowchartPlan in plan.Flowcharts)
            {
                Transform holder = flowchartPlan.Root < roots.Length ?
                    Follow(roots[flowchartPlan.Root].transform, flowchartPlan.ChildPath) :
                    null;
                Flowchart flowchart = holder != null ?
                    holder.GetComponent<Flowchart>() :
                    null;
                if (flowchart == null)
                {
                    failures.Add($"Flowchart '{flowchartPlan.Name}' wasn't found again");
                    continue;
                }

                foreach (ItemPlan item in flowchartPlan.Items)
                {
                    string failure = item.IsVariable ?
                        ApplyVariable(flowchart, item) :
                        ApplyHandler(flowchart, item);
                    if (failure != null)
                    {
                        failures.Add($"{item.Label} on '{flowchartPlan.Name}' {failure}");
                        continue;
                    }

                    changed = true;
                    kept.Add(new LegacyVariableConverter.Migration
                    {
                        Key = item.Label,
                        Kind = MigrationKind,
                        FromType = "overridden",
                        ToType = item.Type != null ? item.Type.Name : "no handler",
                        Source = flowchartPlan.Name
                    });
                }
            }

            return changed;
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
        private static string ApplyHandler(Flowchart flowchart, ItemPlan item)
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

            return Write(blockObject, HyphandlerField, flowchart.transform, item);
        }

        private static string ApplyVariable(Flowchart flowchart, ItemPlan item)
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

            return Write(element.serializedObject, element.propertyPath, flowchart.transform, item);
        }

        private static string Write(SerializedObject owner, string itemPath, Transform root,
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
                    property.objectReferenceValue = Resolve(leaf.Value, root);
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

        private static UnityObj Resolve(object value, Transform root)
        {
            if (!(value is LocalRef local))
            {
                return value as UnityObj;
            }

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

        #endregion
    }
}
