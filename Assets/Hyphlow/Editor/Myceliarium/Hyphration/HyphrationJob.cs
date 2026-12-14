using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Runs a migration over several editor frames, one step per frame, so the editor stays
	/// responsive and the run can be cancelled between steps. What's been migrated by then
	/// stays migrated.
	/// </summary>
	internal sealed class HyphrationJob
	{
		public HyphrationJob(IReadOnlyList<HyphrationTarget> targets, Func<bool> saveOpenScenes = null,
			Func<string, bool> confirmOverrides = null)
		{
			_targets = targets;
			_run = HyphrationRunner.Run(targets, _log, saveOpenScenes, confirmOverrides, _progress);
		}

		private readonly IReadOnlyList<HyphrationTarget> _targets;
		private readonly List<HyphrationLogEntry> _log = new List<HyphrationLogEntry>();
		private readonly HyphrationProgress _progress = new HyphrationProgress();
		private IEnumerator _run;

		/// <summary>
		/// Starts stepping on each editor tick. Tests leave <paramref name="onEditorTicks"/>
		/// off and call <see cref="Step"/> themselves, since test runs don't tick the editor.
		/// </summary>
		public void Start(bool onEditorTicks = true)
		{
			if (IsRunning || _run == null)
			{
				return;
			}

			IsRunning = true;
			// A reload partway through would drop the job, leaving the rest unmigrated and
			// the scene it was on open
			EditorApplication.LockReloadAssemblies();
			EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
			EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
			if (onEditorTicks)
			{
				EditorApplication.update += OnEditorTick;
			}
		}

		public bool IsRunning { get; private set; }

		private void OnPlayModeStateChanged(PlayModeStateChange change)
		{
			if (change != PlayModeStateChange.ExitingEditMode)
			{
				return;
			}

			if (_progress.CanStop)
			{
				Cancel();
				return;
			}

			// Play Mode can't wait for the job, and stopping it now would lose overrides
			EditorApplication.isPlaying = false;
			string logMessage = "[Hyphration] Play Mode has to wait until the instance " +
				"overrides being kept are written back. Try again once that's done.";
			Debug.LogWarning(logMessage);
		}

		/// <summary>
		/// Stops before the next step. While stopping would lose what instances override
		/// (see <see cref="HyphrationProgress.CanStop"/>), it stops once that's kept instead.
		/// </summary>
		public void Cancel()
		{
			if (!IsRunning)
			{
				return;
			}

			if (!_progress.CanStop)
			{
				_wantsToStop = true;
				return;
			}

			WasCancelled = true;
			string logMessage = $"[Hyphration] Cancelled after {DoneCount} of " +
				$"{TargetCount} target(s). Those already migrated stay that way.";
			Debug.Log(logMessage);
			Finish();
		}

		private bool _wantsToStop;

		public bool WasCancelled { get; private set; }

		/// <summary>
		/// How many targets have been migrated.
		/// </summary>
		public int DoneCount => _progress.TargetsDone;
		public int TargetCount => _targets.Count;

		private void Finish()
		{
			if (!IsRunning)
			{
				return;
			}

			IsRunning = false;
			EditorApplication.update -= OnEditorTick;
			EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
			EditorApplication.UnlockReloadAssemblies();
			(_run as IDisposable)?.Dispose();
			_run = null;
			SaveLog();
			Finished();
		}

		/// <summary>
		/// Where to keep this run's log as a text file once it ends, or null to not keep it.
		/// </summary>
		public string LogFolder { get; set; }

		/// <summary>
		/// The file this run's log went into, once it has ended.
		/// </summary>
		public string LogFilePath { get; private set; }

		private void SaveLog()
		{
			if (LogFolder == null || _log.Count == 0)
			{
				return;
			}

			try
			{
				LogFilePath = HyphrationLogText.SaveRun(_log, LogFolder);
				Debug.Log($"[Hyphration] This run's log is in {LogFilePath}");
			}
			catch (Exception e)
			{
				// The migration itself is done; only the copy of its log is missing
				Debug.LogException(e);
			}
		}

		/// <summary>
		/// Once, when the job is done, cancelled or failed.
		/// </summary>
		public event Action Finished = delegate { };

		private void OnEditorTick()
		{
			Step();
		}

		/// <summary>
		/// Does the next step. Returns whether there's more to do.
		/// </summary>
		public bool Step()
		{
			if (!IsRunning)
			{
				return false;
			}

			bool hasMore;
			try
			{
				hasMore = _run.MoveNext();
			}
			catch (Exception e)
			{
				// The runner catches what goes wrong with each target, so this is a bug
				Debug.LogException(e);
				hasMore = false;
			}

			if (hasMore && _wantsToStop && _progress.CanStop)
			{
				Cancel();
				return false;
			}

			if (hasMore)
			{
				Progressed();
			}
			else
			{
				Finish();
			}

			return hasMore;
		}

		/// <summary>
		/// After each step that leaves more to do.
		/// </summary>
		public event Action Progressed = delegate { };

		public IReadOnlyList<HyphrationLogEntry> Log => _log;

		/// <summary>
		/// The one the next step migrates, or null if that step does something else.
		/// </summary>
		public HyphrationTarget NextTarget => _progress.NextTarget;

		public int StepsDone => _progress.StepsDone;

		/// <summary>
		/// Can grow as the run goes, once it knows what uses the prefabs it migrates.
		/// </summary>
		public int StepCount => _progress.StepCount;

		/// <summary>
		/// What the next step does, for showing.
		/// </summary>
		public string NextStep => _progress.NextStep;
	}
}
