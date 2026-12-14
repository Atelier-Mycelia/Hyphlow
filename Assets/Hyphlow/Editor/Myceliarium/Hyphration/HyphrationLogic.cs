using AtMycelia.Myceliarium;
using System;
using System.Collections.Generic;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// Holds what Hyphration found, which of it the user picked, and the log of what past
    /// migrations did. Migrating works on assets and scenes directly, so none of this
    /// goes on the entry's undo history or counts as unsaved changes.
    /// </summary>
    internal sealed class HyphrationLogic : ControlPanelEntryLogic
    {
        protected override void AdoptState(object loadResult)
        {
            // A rescan shouldn't make the user pick everything again
            HashSet<string> previouslySelected = SelectedPaths();

            Scenes.Clear();
            Prefabs.Clear();
            VariableSets.Clear();

            var found = loadResult as IReadOnlyList<HyphrationTarget> ??
                Array.Empty<HyphrationTarget>();
            for (int i = 0; i < found.Count; i++)
            {
                HyphrationTarget target = found[i];
                target.IsSelected = target.IsSelectable && previouslySelected.Contains(target.Path);

                ListFor(target.Kind).Add(target);
            }

            Changed();
        }

        private HashSet<string> SelectedPaths()
        {
            var paths = new HashSet<string>();
            AddSelectedPaths(Scenes, paths);
            AddSelectedPaths(Prefabs, paths);
            AddSelectedPaths(VariableSets, paths);
            return paths;
        }

        private static void AddSelectedPaths(List<HyphrationTarget> targets, HashSet<string> paths)
        {
            for (int i = 0; i < targets.Count; i++)
            {
                HyphrationTarget current = targets[i];
                if (current.IsSelected)
                {
                    paths.Add(current.Path);
                }
            }
        }

        // The subwindow reads these very instances on each refresh, so they're refilled, not replaced
        public List<HyphrationTarget> Scenes { get; } = new List<HyphrationTarget>();
        public List<HyphrationTarget> Prefabs { get; } = new List<HyphrationTarget>();
        public List<HyphrationTarget> VariableSets { get; } = new List<HyphrationTarget>();

        private List<HyphrationTarget> ListFor(HyphrationTargetKind kind)
        {
            switch (kind)
            {
                case HyphrationTargetKind.Scene:
                    return Scenes;
                case HyphrationTargetKind.Prefab:
                    return Prefabs;
                default:
                    return VariableSets;
            }
        }

        public event Action Changed = delegate { };

        public void SetSelected(HyphrationTarget target, bool selected)
        {
            target.IsSelected = selected && target.IsSelectable;
            Changed();
        }

        public void SetAllSelected(HyphrationTargetKind kind, bool selected)
        {
            List<HyphrationTarget> list = ListFor(kind);
            for (int i = 0; i < list.Count; i++)
            {
                HyphrationTarget current = list[i];
                current.IsSelected = selected && current.IsSelectable;
            }
            Changed();
        }

        public int SelectedSceneCount => HyphrationTarget.CountSelected(Scenes);
        public int SelectedPrefabCount => HyphrationTarget.CountSelected(Prefabs);
        public int SelectedSetCount => HyphrationTarget.CountSelected(VariableSets);

        /// <summary>
        /// Sets first, then prefabs, then scenes, so the log reads in the order the runner works.
        /// </summary>
        public List<HyphrationTarget> GetSelected()
        {
            var selected = new List<HyphrationTarget>();
            for (int i = 0; i < VariableSets.Count; i++)
            {
                HyphrationTarget currentSet = VariableSets[i];
                if (currentSet.IsSelected)
                {
                    selected.Add(currentSet);
                }
            }
            for (int i = 0; i < Prefabs.Count; i++)
            {
                HyphrationTarget currentPrefab = Prefabs[i];
                if (currentPrefab.IsSelected)
                {
                    selected.Add(currentPrefab);
                }
            }
            for (int i = 0; i < Scenes.Count; i++)
            {
                HyphrationTarget currentScene = Scenes[i];
                if (currentScene.IsSelected)
                {
                    selected.Add(currentScene);
                }
            }
            return selected;
        }

        public void AddToLog(IReadOnlyList<HyphrationLogEntry> entries)
        {
            // Newest first, with each run's entries kept in their own order
            Log.InsertRange(0, entries);
            Changed();
        }

        /// <summary>
        /// Newest first.
        /// </summary>
        public List<HyphrationLogEntry> Log { get; } = new List<HyphrationLogEntry>();

        public void ClearLog()
        {
            Log.Clear();
            Changed();
        }
    }
}
