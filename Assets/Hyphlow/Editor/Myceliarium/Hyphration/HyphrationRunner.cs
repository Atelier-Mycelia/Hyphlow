using AtMycelia.Hyphlow.EditorExt;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Does the migrating for Hyphration. Each target gets its own log entry, and one
	/// failing doesn't stop the rest. Migrating prefabs also keeps what their instances
	/// elsewhere in the project override (see <see cref="InstanceOverrideCarrier"/>).
	/// </summary>
	internal static class HyphrationRunner
	{
		/// <summary>
		/// Does one step of the run each time it's moved along: one target, or one scene or
		/// prefab that uses the prefabs being migrated. Nothing happens until it's enumerated.
		/// Adds nothing in Play Mode, or if the user says no to
		/// <paramref name="saveOpenScenes"/> (asked before any scene is migrated or changed;
		/// Unity's own prompt to save modified scenes by default) or to
		/// <paramref name="confirmOverrides"/> (asked with a summary when migrating the
		/// prefabs affects overrides elsewhere; a dialog by default).
		/// </summary>
		public static IEnumerator Run(IReadOnlyList<HyphrationTarget> targets,
			List<HyphrationLogEntry> log, Func<bool> saveOpenScenes = null,
			Func<string, bool> confirmOverrides = null, HyphrationProgress progress = null)
		{
			progress ??= new HyphrationProgress();
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				string logMessage = "[Hyphration] Can't migrate during Play Mode.";
				Debug.LogWarning(logMessage);
				yield break;
			}

			List<HyphrationTarget> ordered = InMigrationOrder(targets);
			List<string> prefabPaths = ordered
				.Where(target => target.Kind == HyphrationTargetKind.Prefab)
				.Select(target => target.Path)
				.ToList();
			List<string> dependents = InstanceOverrideCarrier.FindDependents(prefabPaths);

			// A migrated scene gets saved, which would also save any edits the user had yet
			// to. So do scenes that use the prefabs, to keep their overrides. Scenes left
			// with unsaved changes are refused (see MigrateScene).
			bool anyScenes = ordered.Any(target => target.Kind == HyphrationTargetKind.Scene);
			bool savesScenes = anyScenes || dependents.Exists(IsScenePath);
			saveOpenScenes ??= EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo;
			if (savesScenes && !saveOpenScenes())
			{
				yield break;
			}

			var carrier = new InstanceOverrideCarrier(prefabPaths);
			progress.StepCount = dependents.Count + ordered.Count;

			// Has to happen while the prefabs still hold what instances override
			for (int i = 0; i < dependents.Count; i++)
			{
				string dependent = dependents[i];
				progress.NextStep = $"Looking for instance overrides in '{NameOf(dependent)}'";
				yield return progress;
				WithNoticePaused(() => carrier.Capture(dependent));
				progress.StepsDone++;
			}

			var alreadyLogged = new HashSet<string>();
			if (carrier.HasSomethingToReport)
			{
				LogProblems(carrier, alreadyLogged);
				confirmOverrides ??= AskAboutOverrides;
				if (!confirmOverrides(carrier.Summarize()))
				{
					yield break;
				}
			}

			Dictionary<string, string> blocked = carrier.FindBlocked();
			List<string> withListOverrides = carrier.AssetsWithListOverrides();
			List<string> toApplyTo = carrier.AssetsToApplyTo();
			progress.StepCount += withListOverrides.Count + toApplyTo.Count;

			// From the first change on, what instances override only lives in the carrier
			progress.CanStop = !carrier.HasValuesToCarry;
			for (int i = 0; i < withListOverrides.Count; i++)
			{
				string path = withListOverrides[i];
				progress.NextStep = $"Taking the variable list overrides off '{NameOf(path)}'";
				yield return progress;
				WithNoticePaused(() => carrier.RemoveListOverrides(path));
				progress.StepsDone++;
			}

			bool carried = false;
			for (int i = 0; i < ordered.Count; i++)
			{
				HyphrationTarget target = ordered[i];
				// Before the scenes, whose own migration shouldn't see the prefabs' defaults
				if (!carried && target.Kind == HyphrationTargetKind.Scene)
				{
					carried = true;
					foreach (object step in CarryOverrides(carrier, toApplyTo, log,
						alreadyLogged, progress))
					{
						yield return step;
					}
				}

				// Ahead of the work, so a progress display can show what's about to happen
				progress.NextTarget = target;
				progress.NextStep = $"Migrating {progress.TargetsDone + 1} of {ordered.Count}: " +
					target.DisplayName;
				yield return progress;

				HyphrationLogEntry entry = blocked.TryGetValue(target.Path, out string why) ?
					NotMigrated(target, why) :
					MigrateGuarded(target);
				log.Add(entry);
				LogToConsole(entry);
				progress.TargetsDone++;
				progress.StepsDone++;
				progress.NextTarget = null;
			}

			if (!carried)
			{
				foreach (object step in CarryOverrides(carrier, toApplyTo, log, alreadyLogged,
					progress))
				{
					yield return step;
				}
			}
		}

		// Sets, then prefabs with bases ahead of what builds on them, then scenes, so that
		// what scenes inherit from prefabs is migrated by the time they are
		private static List<HyphrationTarget> InMigrationOrder(IReadOnlyList<HyphrationTarget> targets)
		{
			return targets.OrderBy(KindOrder)
				.ThenBy(DependencyCount)
				.ToList();
		}

		private static int KindOrder(HyphrationTarget target)
		{
			switch (target.Kind)
			{
				case HyphrationTargetKind.VariableSet:
					return 0;
				case HyphrationTargetKind.Prefab:
					return 1;
				default:
					return 2;
			}
		}

		// A base prefab has fewer dependencies than whatever builds on it
		private static int DependencyCount(HyphrationTarget target)
		{
			return target.Kind == HyphrationTargetKind.Prefab ?
				AssetDatabase.GetDependencies(target.Path, true).Length :
				0;
		}

		private static bool IsScenePath(string path)
		{
			return path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase);
		}

		private static string NameOf(string path)
		{
			return System.IO.Path.GetFileNameWithoutExtension(path);
		}

		// The carrier opens scenes, which the Fungus-era notice would otherwise speak up about
		private static void WithNoticePaused(Action action)
		{
			HyphrationNotice.IsPaused = true;
			try
			{
				action();
			}
			finally
			{
				HyphrationNotice.IsPaused = false;
			}
		}

		// Into the console before the user is asked, so the summary's "see the Console" holds
		private static void LogProblems(InstanceOverrideCarrier carrier, HashSet<string> alreadyLogged)
		{
			foreach (string problem in carrier.Problems)
			{
				string logMessage = $"[Hyphration] {problem}";
				Debug.LogError(logMessage);
				alreadyLogged.Add(problem);
			}
		}

		private static bool AskAboutOverrides(string summary)
		{
			return EditorUtility.DisplayDialog("Hyphration", summary, "Migrate", "Cancel");
		}

		private static IEnumerable CarryOverrides(InstanceOverrideCarrier carrier,
			List<string> toApplyTo, List<HyphrationLogEntry> log, HashSet<string> alreadyLogged,
			HyphrationProgress progress)
		{
			for (int i = 0; i < toApplyTo.Count; i++)
			{
				string path = toApplyTo[i];
				progress.NextStep = $"Keeping the instance overrides in '{NameOf(path)}'";
				yield return progress;

				HyphrationLogEntry entry = null;
				WithNoticePaused(() => entry = carrier.Apply(path));
				log.Add(entry);
				LogToConsole(entry);
				progress.StepsDone++;
			}

			// Problems shown before the confirmation still belong in the log
			foreach (HyphrationLogEntry entry in carrier.ProblemEntries())
			{
				log.Add(entry);
				bool inConsoleAlready = alreadyLogged.Contains(entry.FailureMessage);
				if (!inConsoleAlready)
				{
					LogToConsole(entry);
				}
			}

			progress.CanStop = true;
		}

		private static HyphrationLogEntry NotMigrated(HyphrationTarget target, string why)
		{
			return new HyphrationLogEntry
			{
				Kind = target.Kind,
				DisplayName = target.DisplayName,
				Path = target.Path,
				Succeeded = false,
				FailureMessage = $"Left as it was, since {why}"
			};
		}

		// Separate from Run, since an iterator can't yield inside a try that has a catch
		private static HyphrationLogEntry MigrateGuarded(HyphrationTarget target)
		{
			var entry = new HyphrationLogEntry
			{
				Kind = target.Kind,
				DisplayName = target.DisplayName,
				Path = target.Path
			};

			try
			{
				switch (target.Kind)
				{
					case HyphrationTargetKind.VariableSet:
						MigrateSet(target.Path, entry);
						break;

					case HyphrationTargetKind.Prefab:
						MigratePrefab(target.Path, entry);
						break;

					default:
						MigrateScene(target.Path, entry);
						break;
				}
			}
			catch (Exception e)
			{
				Debug.LogException(e);
				entry.Succeeded = false;
				entry.FailureMessage = e.Message;
			}

			return entry;
		}

		private static void MigrateSet(string path, HyphrationLogEntry entry)
		{
			VariableSet set = AssetDatabase.LoadAssetAtPath<VariableSet>(path);
			if (set == null)
			{
				string logMessage = $"No Variable Set found at '{path}'.";
				throw new InvalidOperationException(logMessage);
			}

			HyphrationMigrators.Migrate(set, entry);

			if (entry.MigratedCount > 0)
			{
				AssetDatabase.SaveAssetIfDirty(set);
			}
		}

		// All of a prefab's Flowcharts go together, as with scenes. It's saved only if
		// something in it changed.
		private static void MigratePrefab(string path, HyphrationLogEntry entry)
		{
			PrefabEditing.Edit(path, contents =>
			{
				List<Flowchart> flowcharts = contents.GetComponentsInChildren<Flowchart>(true)
					.ToList();
				HyphrationMigrators.Migrate(flowcharts, entry);
				return entry.MigratedCount > 0;
			});
		}

		// All of a scene's Flowcharts go together, since any of them can link to another's
		// variables. The scene is saved only if something in it changed.
		private static void MigrateScene(string path, HyphrationLogEntry entry)
		{
			Scene scene = SceneManager.GetSceneByPath(path);
			bool wasInHierarchy = scene.IsValid();
			bool wasLoaded = wasInHierarchy && scene.isLoaded;
			if (wasLoaded && scene.isDirty)
			{
				string logMessage = "The scene is open with unsaved changes. Save or close " +
					"it first.";
				throw new InvalidOperationException(logMessage);
			}

			HyphrationNotice.IsPaused = true;
			try
			{
				if (!wasLoaded)
				{
					scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
				}

				List<Flowchart> flowcharts = scene.GetRootGameObjects()
					.SelectMany(root => root.GetComponentsInChildren<Flowchart>(true))
					.ToList();
				HyphrationMigrators.Migrate(flowcharts, entry);

				if (entry.MigratedCount > 0)
				{
					EditorSceneManager.MarkSceneDirty(scene);
					if (!EditorSceneManager.SaveScene(scene))
					{
						string logMessage = $"Couldn't save the scene at '{path}'.";
						throw new InvalidOperationException(logMessage);
					}
				}
			}
			finally
			{
				HyphrationNotice.IsPaused = false;
				// Left as the user had it. If migrating failed partway, closing without
				// saving also throws away what was done.
				if (!wasLoaded && scene.IsValid())
				{
					EditorSceneManager.CloseScene(scene, removeScene: !wasInHierarchy);
				}
			}
		}

		private static void LogToConsole(HyphrationLogEntry entry)
		{
			bool targetingScene = entry.Kind == HyphrationTargetKind.Scene;
			bool targetingPrefab = entry.Kind == HyphrationTargetKind.Prefab;
			string kind = null;
			if (targetingScene || targetingPrefab)
			{
				kind = entry.Kind.ToString();
			}
			else
			{
				kind = "Variable Set";
			}

			if (!entry.Succeeded)
			{
				string logMessage = $"[Hyphration] Failed to migrate {kind} '{entry.DisplayName}': " +
					entry.FailureMessage;
				Debug.LogError(logMessage);
				return;
			}

			string skipped = entry.SkippedCount > 0 ?
				$", left {entry.SkippedCount} alone" :
				string.Empty;
			string rawMessage = $"[Hyphration] Migrated {entry.MigratedCount} " +
				$"item(s){skipped} in {kind} '{entry.DisplayName}' ({entry.Path}).";
			var message = new StringBuilder(rawMessage);

			for (int i = 0; i < entry.Migrations.Count; i++)
			{
				HyphrationMigration migration = entry.Migrations[i];
				string source = string.IsNullOrEmpty(migration.Source) ?
					string.Empty :
					$" on Flowchart '{migration.Source}'";
				string what = string.IsNullOrEmpty(migration.Kind) ?
					"variable" :
					migration.Kind;
				string outcome = migration.WasSkipped ?
					$"{migration.FromType} left alone: {migration.SkipReason}" :
					$"{migration.FromType} → {migration.ToType}";
				message.Append($"\n  - {what} '{migration.Key}'{source}: {outcome}");
			}

			string finalMessage = message.ToString();
			Debug.Log(finalMessage);
		}
	}
}
