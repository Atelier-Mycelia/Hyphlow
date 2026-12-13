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
	/// failing doesn't stop the rest. For now, Variable Sets and scenes can be migrated.
	/// </summary>
	internal static class HyphrationRunner
	{
		/// <summary>
		/// Migrates one target per step, adding its entry to <paramref name="log"/>.
		/// Nothing happens until this is enumerated. Adds nothing in Play Mode, or if the
		/// user cancels <paramref name="saveOpenScenes"/>: asked before any scene is
		/// migrated (Unity's own prompt to save modified scenes, by default).
		/// </summary>
		public static IEnumerator Run(IReadOnlyList<HyphrationTarget> targets,
			List<HyphrationLogEntry> log, Func<bool> saveOpenScenes = null)
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				string logMessage = "[Hyphration] Can't migrate during Play Mode.";
				Debug.LogWarning(logMessage);
				yield break;
			}

			// A migrated scene gets saved, which would also save any edits the user had yet
			// to. Scenes left with unsaved changes are refused (see MigrateScene).
			bool anyScenes = targets.Any(target => target.Kind == HyphrationTargetKind.Scene);
			saveOpenScenes ??= EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo;
			if (anyScenes && !saveOpenScenes())
			{
				yield break;
			}

			for (int i = 0; i < targets.Count; i++)
			{
				// Ahead of the work, so a progress display can show what's about to happen
				yield return null;
                HyphrationTarget currentTarg = targets[i];
				HyphrationLogEntry entry = MigrateGuarded(currentTarg);
				log.Add(entry);
				LogToConsole(entry);
			}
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

					case HyphrationTargetKind.Scene:
						MigrateScene(target.Path, entry);
						break;

					default:
						string logMessage = "Prefabs can't be migrated yet.";
						throw new NotSupportedException(logMessage);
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
