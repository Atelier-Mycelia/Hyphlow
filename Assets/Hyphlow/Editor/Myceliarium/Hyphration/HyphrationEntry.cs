using AtMycelia.Myceliarium;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// Control Panel entry for bringing projects made with earlier Hyphlow versions (or
    /// Fungus) up to date: for now, scenes and Variable Sets.
    ///
    /// Unlike the other entries, there's no saver: migrating isn't an edit that waits for
    /// Save. It rewrites the chosen assets right away, once the user confirms.
    /// </summary>
    public sealed class HyphrationEntry : ControlPanelEntry, IAtMyceliaControlPanelEntry
    {
        public override string SortingName => "Hyphration";
        public override int SortingOrder => 200; // After the entries that manage settings

        protected override Type SidebarTabType => typeof(HyphrationTab);
        protected override Type SubwindowType => typeof(HyphrationSubwindow);
        protected override Type LoaderType => typeof(HyphrationLoader);
        protected override Type LogicType => typeof(HyphrationLogic);

        protected override void PrepareLogic()
        {
            base.PrepareLogic();

            // The subwindow was made before the logic, so it's only now there's state to show
            HyphrationLogic logic = HyphrationState;
            var context = new HyphrationSubwindowContext
            {
                Scenes = logic.Scenes,
                Prefabs = logic.Prefabs,
                VariableSets = logic.VariableSets,
                Log = logic.Log
            };
            HyphrationWindow?.UseState(context);
        }

        private HyphrationLogic HyphrationState => Logic as HyphrationLogic;
        private HyphrationSubwindow HyphrationWindow => _subwindow as HyphrationSubwindow;

        protected override void SetSubs(bool wantsSubsActive)
        {
            base.SetSubs(wantsSubsActive);

            HyphrationSubwindow subwindow = HyphrationWindow;
            HyphrationLogic logic = HyphrationState;
            if (subwindow == null || logic == null)
            {
                return;
            }

            if (wantsSubsActive)
            {
                subwindow.RescanRequested += Rescan;
                subwindow.MigrateRequested += OnMigrateRequested;
                subwindow.CancelRequested += CancelJob;
                subwindow.ClearLogRequested += logic.ClearLog;
                subwindow.CopyLogRequested += CopyLog;
                subwindow.SelectionRequested += logic.SetSelected;
                subwindow.KindSelectionRequested += logic.SetAllSelected;
                logic.Changed += subwindow.Refresh;
            }
            else
            {
                subwindow.RescanRequested -= Rescan;
                subwindow.MigrateRequested -= OnMigrateRequested;
                subwindow.CancelRequested -= CancelJob;
                subwindow.ClearLogRequested -= logic.ClearLog;
                subwindow.CopyLogRequested -= CopyLog;
                subwindow.SelectionRequested -= logic.SetSelected;
                subwindow.KindSelectionRequested -= logic.SetAllSelected;
                logic.Changed -= subwindow.Refresh;
            }
        }

        private void CopyLog()
        {
            string heading = $"Hyphration log, copied {DateTime.Now:yyyy-MM-dd HH:mm:ss} (newest first)";
            EditorGUIUtility.systemCopyBuffer = HyphrationLogText.Format(HyphrationState.Log, heading);
        }

        private void Rescan()
        {
            // Loading again hands the logic a fresh scan, and refreshes the subwindow
            HandleLoading();
        }

        private HyphrationJob _job;

        private void OnMigrateRequested()
        {
            HyphrationLogic logic = HyphrationState;
            var selected = logic.GetSelected();
            bool alreadyRunning = _job != null && _job.IsRunning;
            if (selected.Count == 0 || alreadyRunning)
            {
                return;
            }

            if (!UserConfirms(logic))
            {
                return;
            }

            _job = new HyphrationJob(selected) { LogFolder = HyphrationLogText.LogFolder };
            _job.Progressed += ShowJobProgress;
            _job.Finished += OnJobFinished;
            HyphrationWindow.ShowOverview();
            ShowJobProgress();
            _job.Start();
        }

        private static bool UserConfirms(HyphrationLogic logic)
        {
            string message = $"Hyphration is about to migrate {logic.SelectedSceneCount} " +
                $"scene(s), {logic.SelectedPrefabCount} prefab(s) and " +
                $"{logic.SelectedSetCount} Variable Set(s), saving each one it changes. " +
                "Scenes that are open with unsaved changes are left alone. This can't be " +
                "undone from Unity, so make sure your work is committed or backed up first.";
            return EditorUtility.DisplayDialog("Migrate with Hyphration?", message, "Migrate",
                "Cancel");
        }

        private void ShowJobProgress()
        {
            HyphrationWindow?.ShowProgress(_job.StepsDone, _job.StepCount, _job.NextStep);
        }

        private void OnJobFinished()
        {
            HyphrationJob finished = _job;
            _job = null;
            HyphrationWindow.HideProgress();
            if (finished.Log.Count == 0)
            {
                return; // Didn't start, so there's nothing to log or show
            }

            HyphrationState.AddToLog(finished.Log);
            Rescan(); // Counts changed, and the sets that are done are now unselectable
            HyphrationWindow.ShowOverview();
            HyphrationWindow.ShowLatestLogEntry();
        }

        private void CancelJob()
        {
            _job?.Cancel();
        }

        // The job reports to this entry's page, so it doesn't outlive it. What it migrated
        // by then is still in the console.
        public override void Dispose()
        {
            if (_job != null)
            {
                _job.Progressed -= ShowJobProgress;
                _job.Finished -= OnJobFinished;
                _job.Cancel();
                _job = null;
            }

            base.Dispose();
        }
    }
}
