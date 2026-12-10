using AtMycelia.Hyphlow.EditorExt;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Does the migrating for Hyphration. Each target gets its own log entry, and one
	/// failing doesn't stop the rest. For now, only Variable Sets can be migrated.
	/// </summary>
	internal static class HyphrationRunner
	{
		/// <summary>
		/// Migrates one target per step, adding its entry to <paramref name="log"/>.
		/// Nothing happens until this is enumerated. Adds nothing in Play Mode.
		/// </summary>
		public static IEnumerator Run(IReadOnlyList<HyphrationTarget> targets,
			List<HyphrationLogEntry> log)
		{
			if (EditorApplication.isPlayingOrWillChangePlaymode)
			{
				string logMessage = "[Hyphration] Can't migrate during Play Mode.";
				Debug.LogWarning(logMessage);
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
				if (target.Kind != HyphrationTargetKind.VariableSet)
				{
					string logMessage = "Scenes and prefabs can't be migrated yet.";
					throw new NotSupportedException(logMessage);
				}

				MigrateSet(target.Path, entry);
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

            var setMigrators = HyphrationMigrators.Of<IVariableSetMigrator>();
			foreach (IVariableSetMigrator migrator in setMigrators)
			{
				migrator.Migrate(set, entry);
			}

			if (entry.MigratedCount > 0)
			{
				AssetDatabase.SaveAssetIfDirty(set);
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
				LegacyVariableConverter.Migration migration = entry.Migrations[i];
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
