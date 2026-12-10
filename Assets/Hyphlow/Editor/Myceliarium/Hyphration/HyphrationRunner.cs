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
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Hyphration] Can't migrate during Play Mode.");
                return null;
            }

            var prefabPaths = new List<string>();
            bool anyScenes = false;
            for (int i = 0; i < targets.Count; i++)
            {
                anyScenes |= targets[i].Kind == HyphrationTargetKind.Scene;
                if (targets[i].Kind == HyphrationTargetKind.Prefab)
                {
                    prefabPaths.Add(targets[i].Path);
                }
            }

            List<string> dependents = InstanceOverrideCarrier.FindDependents(prefabPaths);
            // Scenes using the prefabs may need saving too, to keep their overrides
            bool savesScenes = anyScenes || dependents.Exists(path =>
                path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase));

            // Saving a migrated scene would otherwise also save whatever else is unsaved in it
            if (savesScenes &&
                !(saveOpenScenes ?? EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo)())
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
                InstanceOverrideCarrier carrier =
                    InstanceOverrideCarrier.Capture(prefabPaths, dependents);
                if (carrier.HasSomethingToReport)
                {
                    EditorUtility.ClearProgressBar();
                    foreach (string problem in carrier.Problems)
                    {
                        Debug.LogWarning($"[Hyphration] {problem}");
                    }

                    if (!(confirmOverrides ?? AskAboutOverrides)(carrier.Summarize()))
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
                        LogToConsole(entry);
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

        private static bool AskAboutOverrides(string summary)
        {
            return EditorUtility.DisplayDialog(ProgressTitle, summary, "Migrate", "Cancel");
        }

        // Sets, then prefabs with bases ahead of what builds on them, then scenes
        private static List<HyphrationTarget> InMigrationOrder(IReadOnlyList<HyphrationTarget> targets)
        {
            return targets.OrderBy(target => target.Kind == HyphrationTargetKind.Scene ?
                    2 :
                    target.Kind == HyphrationTargetKind.Prefab ? 1 : 0)
                .ThenBy(target => target.Kind == HyphrationTargetKind.Prefab ?
                    AssetDatabase.GetDependencies(target.Path, true).Length :
                    0)
                .ToList();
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
            // Saving it would also save the edits the user chose not to save
            if (scene.IsValid() && scene.isDirty)
            {
                throw new InvalidOperationException("The scene is open with unsaved changes. " +
                    "Save or close it first.");
            }

            if (!scene.IsValid())
            {
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                openedScenes.Add(scene);
            }

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Flowchart[] flowcharts = roots[i].GetComponentsInChildren<Flowchart>(true);
                for (int j = 0; j < flowcharts.Length; j++)
                {
                    HyphrationSteps.MigrateFlowchart(flowcharts[j], recordUndo: false, migrations);
                }
            }

            if (migrations.Exists(migration => !migration.WasSkipped))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new InvalidOperationException($"Couldn't save scene '{path}'.");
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
                    HyphrationSteps.MigrateFlowchart(flowcharts[i], recordUndo: false, migrations);
                }

                return migrations.Exists(migration => !migration.WasSkipped);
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
                throw new InvalidOperationException($"No Variable Set found at '{path}'.");
            }

            if (HyphrationSteps.MigrateSet(set, migrations) > 0)
            {
                AssetDatabase.SaveAssetIfDirty(set);
            }
        }

        private static void LogToConsole(HyphrationLogEntry entry)
        {
            string kind = entry.Kind == HyphrationTargetKind.Scene ?
                "scene" :
                entry.Kind == HyphrationTargetKind.Prefab ?
                "prefab" :
                "Variable Set";
            if (!entry.Succeeded)
            {
                Debug.LogError($"[Hyphration] Failed to migrate {kind} '{entry.DisplayName}': " +
                    entry.FailureMessage);
                return;
            }

            string skipped = entry.SkippedCount > 0 ?
                $", left {entry.SkippedCount} alone" :
                string.Empty;
            var message = new StringBuilder($"[Hyphration] Migrated {entry.MigratedCount} " +
                $"item(s){skipped} in {kind} '{entry.DisplayName}' ({entry.Path}).");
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

            Debug.Log(message.ToString());
        }
    }
}
