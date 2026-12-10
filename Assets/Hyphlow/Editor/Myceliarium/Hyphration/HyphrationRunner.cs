using AtMycelia.Hyphlow.EditorExt;
using System;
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
    /// failing doesn't stop the rest.
    /// </summary>
    internal static class HyphrationRunner
    {
        private const string ProgressTitle = "Hyphration";

        /// <summary>
        /// Null if the run didn't start: Play Mode, or the user cancelled the prompt to
        /// save their open scenes first or the one about instance overrides.
        /// <paramref name="confirmOverrides"/> is asked (a dialog by default) when migrating
        /// the prefabs affects overrides elsewhere in the project, and
        /// <paramref name="saveOpenScenes"/> before any scene gets saved (Unity's own prompt
        /// by default).
        /// </summary>
        public static IReadOnlyList<HyphrationLogEntry> Run(IReadOnlyList<HyphrationTarget> targets,
            Func<string, bool> confirmOverrides = null, Func<bool> saveOpenScenes = null)
        {
            #region Refuse to run in Play Mode
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                string logMessage = "[Hyphration] Can't migrate during Play Mode.";
                Debug.LogWarning(logMessage);
                return null;
            }
            #endregion

            #region Find Prefab Paths
            var prefabPaths = new List<string>();
            bool targetingAnyScenes = false;
            for (int i = 0; i < targets.Count; i++)
            {
                HyphrationTarget targetEl = targets[i];
                targetingAnyScenes |= targetEl.Kind == HyphrationTargetKind.Scene;
                if (targetEl.Kind == HyphrationTargetKind.Prefab)
                {
                    prefabPaths.Add(targetEl.Path);
                }
            }
            #endregion

            List<string> dependents = InstanceOverrideCarrier.FindDependents(prefabPaths);
            // Scenes using the prefabs may need saving too, to keep their overrides
            bool savesScenes = targetingAnyScenes || dependents.Exists(IsPathToUnityScene);
            saveOpenScenes ??= EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo;
            // Saving a migrated scene would otherwise also save whatever else is unsaved in it
            if (savesScenes && !saveOpenScenes())
            {
                return null;
            }

            var log = new List<HyphrationLogEntry>(targets.Count);
            // Only these get closed afterwards; scenes the user already had open stay as they are
            var openedScenes = new List<Scene>();

            try
            {
                // Has to happen while the prefabs still hold what instances override
                EditorUtility.DisplayProgressBar(ProgressTitle, "Looking for instance overrides", 0f);
                var carrier = InstanceOverrideCarrier.Capture(prefabPaths, dependents);
                var alreadyLogged = new HashSet<string>();
                if (carrier.HasSomethingToReport)
                {
                    confirmOverrides ??= AskAboutOverrides;
                    EditorUtility.ClearProgressBar();
                    foreach (string problem in carrier.Problems)
                    {
                        string logMessage = $"[Hyphration] {problem}";
                        Debug.LogError(logMessage);
                        alreadyLogged.Add(problem);
                    }

                    var summary = carrier.Summarize();
                    if (!confirmOverrides(summary))
                    {
                        return null;
                    }
                }

                Dictionary<string, string> blocked = carrier.RemoveSlotOverrides();

                List<HyphrationTarget> ordered = InMigrationOrder(targets);
                bool carried = false;
                for (int i = 0; i < ordered.Count; i++)
                {
                    HyphrationTarget target = ordered[i];
                    // Before the scenes, whose own steps shouldn't see the prefabs' defaults
                    if (!carried && target.Kind == HyphrationTargetKind.Scene)
                    {
                        CarryOverrides();
                    }

                    EditorUtility.DisplayProgressBar(ProgressTitle, target.DisplayName,
                        (float)i / ordered.Count);

                    HyphrationLogEntry entry = blocked.TryGetValue(target.Path, out string why) ?
                        NotMigrated(target, why) :
                        MigrateGuarded(target, openedScenes);
                    log.Add(entry);
                    LogToConsole(entry);
                }

                if (!carried)
                {
                    CarryOverrides();
                }

                void CarryOverrides()
                {
                    carried = true;
                    foreach (HyphrationLogEntry entry in carrier.Apply())
                    {
                        log.Add(entry);
                        // Problems shown before the confirmation still belong in the returned log
                        bool inConsoleAlready = entry.FailureMessage != null &&
                            alreadyLogged.Contains(entry.FailureMessage);
                        if (!inConsoleAlready)
                        {
                            LogToConsole(entry);
                        }
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                foreach (Scene opened in openedScenes)
                {
                    if (opened.IsValid() && opened.isLoaded)
                    {
                        EditorSceneManager.CloseScene(opened, true);
                    }
                }
                AssetDatabase.SaveAssets();
            }

            return log;
        }

        private static bool IsPathToUnityScene(string path)
        {
            return path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase);
        }

        private static bool AskAboutOverrides(string summary)
        {
            return EditorUtility.DisplayDialog(ProgressTitle, summary, "Migrate", "Cancel");
        }

        // Sets, then prefabs with bases ahead of what builds on them, then scenes
        private static List<HyphrationTarget> InMigrationOrder(IReadOnlyList<HyphrationTarget> targets)
        {
            return targets.OrderBy(TargetOrderingFirstPass)
                .ThenBy(TargetOrderingSecondPass)
                .ToList();
        }

        private static int TargetOrderingFirstPass(HyphrationTarget target)
        {
            // Variable Sets, then prefabs, then scenes, so what scenes inherit
            // from prefabs is already migrated
            bool targetingScene = target.Kind == HyphrationTargetKind.Scene;
            bool targetingPrefab = target.Kind == HyphrationTargetKind.Prefab;
            int result = 0;
            if (targetingScene)
            {
                result = 2;
            }
            else if (targetingPrefab)
            {
                result = 1;
            }
            return result;
        }

        private static int TargetOrderingSecondPass(HyphrationTarget target)
        {
            // A base prefab has fewer dependencies than whatever builds on it
            bool targetingPrefab = target.Kind == HyphrationTargetKind.Prefab;
            int result = 0;
            if (targetingPrefab)
            {
                result = AssetDatabase.GetDependencies(target.Path, true).Length;
            }
            return result;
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

        private static HyphrationLogEntry MigrateGuarded(HyphrationTarget target,
            List<Scene> openedScenes)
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
                    case HyphrationTargetKind.Scene:
                        MigrateScene(target.Path, entry.Migrations, openedScenes);
                        break;

                    case HyphrationTargetKind.Prefab:
                        MigratePrefab(target.Path, entry.Migrations);
                        break;

                    default:
                        MigrateSet(target.Path, entry.Migrations);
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

        private static void MigrateScene(string path,
            List<LegacyVariableConverter.Migration> migrations, List<Scene> openedScenes)
        {
            Scene scene = FindLoadedScene(path);
            string logMessage = null;
            if (scene.IsValid() && scene.isDirty)
            {
                // Saving it would also save the edits the user chose not to save
                logMessage = "The scene is open with unsaved changes. " +
                    "Save or close it first.";
                throw new InvalidOperationException(logMessage);
            }

            if (!scene.IsValid())
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                openedScenes.Add(scene);
            }

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject currentRoot = roots[i];
                Flowchart[] flowcharts = currentRoot.GetComponentsInChildren<Flowchart>(true);
                for (int j = 0; j < flowcharts.Length; j++)
                {
                    Flowchart currentFlowchart = flowcharts[j];
                    HyphrationSteps.MigrateFlowchart(currentFlowchart, recordUndo: false, migrations);
                }
            }

            if (migrations.Exists(migration => !migration.WasSkipped))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    logMessage = $"Couldn't save scene '{path}'.";
                    throw new InvalidOperationException(logMessage);
                }
            }
        }

        private static void MigratePrefab(string path, List<LegacyVariableConverter.Migration> migrations)
        {
            PrefabEditing.Edit(path, contents =>
            {
                Flowchart[] flowcharts = contents.GetComponentsInChildren<Flowchart>(true);
                for (int i = 0; i < flowcharts.Length; i++)
                {
                    Flowchart currentFlowchart = flowcharts[i];
                    HyphrationSteps.MigrateFlowchart(currentFlowchart, recordUndo: false, migrations);
                }

                bool anyMigrationsWereDone = migrations.Exists(migration => !migration.WasSkipped);
                return anyMigrationsWereDone;
            });
        }

        private static Scene FindLoadedScene(string path)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene candidate = SceneManager.GetSceneAt(i);
                if (candidate.path == path)
                {
                    return candidate;
                }
            }

            return default;
        }

        private static void MigrateSet(string path, List<LegacyVariableConverter.Migration> migrations)
        {
            VariableSet set = AssetDatabase.LoadAssetAtPath<VariableSet>(path);
            if (set == null)
            {
                string logMessage = $"No Variable Set found at '{path}'.";
                throw new InvalidOperationException(logMessage);
            }

            if (HyphrationSteps.MigrateSet(set, migrations) > 0)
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
