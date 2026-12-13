using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Runs a migration over several editor frames, one target per frame, so the editor stays
	/// responsive and the run can be cancelled between targets. What's been migrated by then
	/// stays migrated.
	/// </summary>
	internal sealed class HyphrationJob
	{
		public HyphrationJob(IReadOnlyList<HyphrationTarget> targets, Func<bool> saveOpenScenes = null)
		{
			_targets = targets;
			_run = HyphrationRunner.Run(targets, _log, saveOpenScenes);
		}

		private readonly IReadOnlyList<HyphrationTarget> _targets;
		private readonly List<HyphrationLogEntry> _log = new List<HyphrationLogEntry>();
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
			if (change == PlayModeStateChange.ExitingEditMode)
			{
				Cancel();
			}
		}

		/// <summary>
		/// Stops before the next target.
		/// </summary>
		public void Cancel()
		{
			if (!IsRunning)
			{
				return;
			}

			WasCancelled = true;
			string logMessage = $"[Hyphration] Cancelled after {DoneCount} of " +
				$"{TargetCount} target(s). Those already migrated stay that way.";
			Debug.Log(logMessage);
			Finish();
		}

		public bool WasCancelled { get; private set; }
		public int DoneCount => _log.Count;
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
			Finished();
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
		/// Migrates the next target. Returns whether there's more to do.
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
		/// The one the next step migrates, or null once there are none left.
		/// </summary>
		public HyphrationTarget NextTarget => DoneCount < _targets.Count ?
			_targets[DoneCount] :
			null;
	}
}
