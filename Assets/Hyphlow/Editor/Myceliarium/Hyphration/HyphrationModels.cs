using AtMycelia.Hyphlow.EditorExt;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    internal enum HyphrationTargetKind
    {
        Scene,
        Prefab,
        VariableSet
    }

    /// <summary>
    /// Something Hyphration can migrate: a scene or prefab asset (whose Flowcharts get
    /// migrated) or a Variable Set.
    /// </summary>
    internal sealed class HyphrationTarget
    {
        /// <summary>
        /// Scenes and prefabs can't be checked without opening them, so their count is unknown
        /// until they're migrated.
        /// </summary>
        public const int UnknownCount = -1;

        public HyphrationTargetKind Kind { get; set; }
        public string Path { get; set; }
        public string DisplayName { get; set; }
        public int MigratableCount { get; set; } = UnknownCount;
        public bool IsSelected { get; set; }

        /// <summary>
        /// Sets with nothing to migrate are listed, but can't be picked.
        /// </summary>
        public bool IsSelectable => MigratableCount != 0;
        public bool CountIsKnown => MigratableCount != UnknownCount;

        public static int CountSelected(IReadOnlyList<HyphrationTarget> targets)
        {
            int count = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                count += targets[i].IsSelected ? 1 : 0;
            }
            return count;
        }

        public static int CountSelectable(IReadOnlyList<HyphrationTarget> targets)
        {
            int count = 0;
            for (int i = 0; i < targets.Count; i++)
            {
                count += targets[i].IsSelectable ? 1 : 0;
            }
            return count;
        }
    }

    /// <summary>
    /// Everything the Hyphration subwindow shows. It reads this on each refresh, so the
    /// lists can be refilled in place without handing it a new context.
    /// </summary>
    internal sealed class HyphrationSubwindowContext
    {
        public IReadOnlyList<HyphrationTarget> Scenes { get; set; } =
            Array.Empty<HyphrationTarget>();
        public IReadOnlyList<HyphrationTarget> Prefabs { get; set; } =
            Array.Empty<HyphrationTarget>();
        public IReadOnlyList<HyphrationTarget> VariableSets { get; set; } =
            Array.Empty<HyphrationTarget>();

        /// <summary>
        /// Newest first.
        /// </summary>
        public IReadOnlyList<HyphrationLogEntry> Log { get; set; } =
            Array.Empty<HyphrationLogEntry>();
    }

    /// <summary>
    /// How far a run has got. The runner updates it as it goes.
    /// </summary>
    internal sealed class HyphrationProgress
    {
        public int StepsDone { get; set; }

        /// <summary>
        /// Can grow once the run knows what uses the prefabs it migrates.
        /// </summary>
        public int StepCount { get; set; }

        /// <summary>
        /// What the next step does, for showing.
        /// </summary>
        public string NextStep { get; set; } = string.Empty;

        public int TargetsDone { get; set; }

        /// <summary>
        /// Null while the next step isn't migrating a target.
        /// </summary>
        public HyphrationTarget NextTarget { get; set; }

        /// <summary>
        /// False from when the first prefab or instance gets changed until the values
        /// instances override are carried back, since stopping in between would lose them.
        /// </summary>
        public bool CanStop { get; set; } = true;
    }

    internal sealed class HyphrationLogEntry
    {
        public HyphrationTargetKind Kind { get; set; }
        public string DisplayName { get; set; }
        public string Path { get; set; }

        /// <summary>
        /// Each item that was converted, with its original and new type, and each one that
        /// was left alone, with the reason.
        /// </summary>
        public List<HyphrationMigration> Migrations { get; } =
            new List<HyphrationMigration>();

        public int MigratedCount => Migrations.Count(migration => !migration.WasSkipped);
        public int SkippedCount => Migrations.Count(migration => migration.WasSkipped);
        public bool Succeeded { get; set; } = true;
        public string FailureMessage { get; set; }
        public DateTime Time { get; set; } = DateTime.Now;
    }
}
