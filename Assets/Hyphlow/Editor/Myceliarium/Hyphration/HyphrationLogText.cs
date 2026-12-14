using AtMycelia.Hyphlow.EditorExt;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// The migration log as plain text, worded the way the Hyphration subwindow shows it, so
    /// it can be copied or kept in a file and read without opening the Control Panel.
    /// </summary>
    internal static class HyphrationLogText
    {
        /// <summary>
        /// Where each run's log is kept, one file per run. Library isn't committed, and its
        /// files outlast domain reloads, unlike the subwindow's log.
        /// </summary>
        public const string LogFolder = "Library/HyphrationLogs";

        public static string Summary(IReadOnlyList<HyphrationLogEntry> entries)
        {
            int total = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                total += entries[i].MigratedCount;
            }

            return $"{total} thing(s) migrated across {entries.Count} target(s)";
        }

        public static string Format(IReadOnlyList<HyphrationLogEntry> entries, string heading)
        {
            var text = new StringBuilder();
            text.AppendLine(heading);
            text.AppendLine(Summary(entries));
            for (int i = 0; i < entries.Count; i++)
            {
                text.AppendLine();
                AppendEntry(text, entries[i]);
            }
            return text.ToString();
        }

        private static void AppendEntry(StringBuilder text, HyphrationLogEntry entry)
        {
            string kind = ObjectNames.NicifyVariableName(entry.Kind.ToString());
            text.AppendLine($"== {kind}: {entry.DisplayName}  ({CountText(entry)}, {entry.Time:g})");
            text.AppendLine($"   {entry.Path}");
            if (!entry.Succeeded)
            {
                text.AppendLine($"   Failed: {entry.FailureMessage}");
            }

            foreach (HyphrationMigration migration in entry.Migrations)
            {
                text.AppendLine($"   - {ItemText(migration)}");
                text.AppendLine($"     {TypesText(migration)}");
            }
        }

        public static string CountText(HyphrationLogEntry entry)
        {
            if (!entry.Succeeded)
            {
                return "Failed";
            }

            if (entry.MigratedCount == 0 && entry.SkippedCount == 0)
            {
                return "Nothing to migrate";
            }

            string migrated = $"{entry.MigratedCount} migrated";
            return entry.SkippedCount == 0 ?
                migrated :
                $"{migrated}, {entry.SkippedCount} skipped";
        }

        public static string ItemText(HyphrationMigration migration)
        {
            string key = string.IsNullOrEmpty(migration.Kind) ?
                migration.Key :
                $"{migration.Kind} '{migration.Key}'";

            return string.IsNullOrEmpty(migration.Source) ?
                key :
                $"{key}  •  Flowchart '{migration.Source}'";
        }

        public static string TypesText(HyphrationMigration migration)
        {
            return migration.WasSkipped ?
                $"{migration.FromType}  •  Left alone: {migration.SkipReason}" :
                $"{migration.FromType}  →  {migration.ToType}";
        }

        /// <summary>
        /// Writes one run's entries to a new file in <see cref="LogFolder"/> and returns its
        /// path. The names sort by when the run ended.
        /// </summary>
        public static string SaveRun(IReadOnlyList<HyphrationLogEntry> entries, string folder = LogFolder)
        {
            Directory.CreateDirectory(folder);
            DateTime now = DateTime.Now;
            string path = Path.Combine(folder, $"Hyphration_{now:yyyy-MM-dd_HH-mm-ss}.txt");
            string heading = $"Hyphration run that ended {now:yyyy-MM-dd HH:mm:ss}";
            File.WriteAllText(path, Format(entries, heading), Encoding.UTF8);
            return path;
        }
    }
}
