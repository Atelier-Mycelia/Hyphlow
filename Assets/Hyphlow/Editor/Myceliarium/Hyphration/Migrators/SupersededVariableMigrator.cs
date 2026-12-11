using System;
using System.Collections.Generic;
using AtMycelia.Hyphlow.EditorExt;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// For Muscariable types that a newer one has taken over from. Subclasses say which
	/// variables those are and what replaces each; the replacement takes the original's
	/// place in the list.
	/// </summary>
	internal abstract class SupersededVariableMigrator : IVariableSetMigrator, IFlowchartMigrator
	{
		public abstract int Priority { get; }

		public abstract bool CanMigrate(IVariable variable);

		/// <summary>
		/// A new variable with the old one's key, id, scope, start value and current value.
		/// </summary>
		public abstract Muscariable ReplacementFor(Muscariable old);

		/// <summary>
		/// What the variable would be once migrated: itself, if nothing replaces its type.
		/// </summary>
		public static Muscariable UpToDate(Muscariable variable)
		{
			var varMigrator = HyphrationMigrators.Of<SupersededVariableMigrator>();
			foreach (var migrator in varMigrator)
			{
				if (migrator.CanMigrate(variable))
				{
					return migrator.ReplacementFor(variable);
				}
			}

			return variable;
		}

		public int CountMigratable(VariableSet set)
		{
			return set == null ?
				0 :
				OutdatedMuscarisIn(set).Count;
		}

		private List<Muscariable> OutdatedMuscarisIn(IVariableSource source)
		{
			var results = new List<Muscariable>();
			foreach (IVariable variable in source.Variables)
			{
				if (CanMigrate(variable))
				{
					results.Add((Muscariable)variable);
				}
			}

			return results;
		}

		public void Migrate(VariableSet set, HyphrationLogEntry entry)
		{
			if (set == null)
			{
				return;
			}

			List<Muscariable> outdated = OutdatedMuscarisIn(set);
			foreach (Muscariable old in outdated)
			{
				Muscariable replacement = ReplacementFor(old);
				replacement.Scope = AccessScope.Global; // As everything in a set is
				Swap(set, set.Insert, old, replacement);
				entry.Migrations.Add(HyphrationMigration.ConversionSuccess(old, replacement, string.Empty));
			}

			if (outdated.Count > 0)
			{
				EditorUtility.SetDirty(set);
			}
		}

		private static void Swap(IVariableSource source, Func<int, IVariable, IVariable> insert,
			Muscariable old, Muscariable replacement)
		{
			int index = MigratorUtils.IndexOfReference(source.Variables, old);
			source.RemoveVariable(old);
			insert(index, replacement);
		}

		public int CountMigratable(Flowchart flowchart)
		{
			if (flowchart == null)
			{
				return 0;
			}

			List<Muscariable> outdated = OutdatedMuscarisIn(flowchart);
			return outdated.Count - Inherited(flowchart, outdated, out _).Count;
		}

		public void Migrate(Flowchart flowchart, HyphrationLogEntry entry)
		{
			if (flowchart == null)
			{
				return;
			}

			List<Muscariable> outdated = OutdatedMuscarisIn(flowchart);
			List<Muscariable> inherited = Inherited(flowchart, outdated, out string prefabPath);
			ReportInherited(flowchart, inherited, prefabPath, entry);

			bool changedAnything = false;
			foreach (Muscariable old in outdated)
			{
				if (inherited.Exists(other => ReferenceEquals(other, old)))
				{
					continue;
				}

				Muscariable replacement = ReplacementFor(old);
				Swap(flowchart, flowchart.Insert, old, replacement);
				entry.Migrations.Add(
					HyphrationMigration.ConversionSuccess(old, replacement, flowchart.name));
				changedAnything = true;
			}

			if (changedAnything)
			{
				MigratorUtils.MarkVariablesDirty(flowchart);
			}
		}

		// An instance or variant can't replace the variables it inherits without turning
		// each into an override, so those are left for the prefab they come from. Overrides
		// of their values are carried over when that prefab is migrated (see
		// InstanceOverrideCarrier).
		private static List<Muscariable> Inherited(Flowchart flowchart,
			List<Muscariable> candidates, out string prefabPath)
		{
			var results = new List<Muscariable>();
			prefabPath = null;

			var manager = flowchart.GetComponent<VariableManagerComponent>();
			if (candidates.Count == 0 || manager == null ||
				!PrefabUtility.IsPartOfPrefabInstance(manager) ||
				PrefabUtility.IsAddedComponentOverride(manager))
			{
				return results;
			}

			VariableManagerComponent source = PrefabUtility.GetCorrespondingObjectFromSource(manager);
			if (source == null)
			{
				return results;
			}

			prefabPath = AssetDatabase.GetAssetPath(source);
			var inPrefab = new HashSet<(byte id, Type type)>();
			SerializedProperty list = new SerializedObject(source)
				.FindProperty("_variableManager._muscariables");
			for (int i = 0; list != null && i < list.arraySize; i++)
			{
				if (list.GetArrayElementAtIndex(i).managedReferenceValue is Muscariable variable)
				{
					inPrefab.Add((variable.ItemId, variable.GetType()));
				}
			}

			foreach (Muscariable candidate in candidates)
			{
				if (inPrefab.Contains((candidate.ItemId, candidate.GetType())))
				{
					results.Add(candidate);
				}
			}

			return results;
		}

		private static void ReportInherited(Flowchart flowchart, List<Muscariable> inherited,
			string prefabPath, HyphrationLogEntry entry)
		{
			if (inherited.Count == 0)
			{
				return;
			}

			var keys = new List<string>(inherited.Count);
			foreach (Muscariable variable in inherited)
			{
				keys.Add(variable.Key);
				entry.Migrations.Add(new HyphrationMigration
				{
					Key = variable.Key,
					FromType = variable.GetType().Name,
					Source = flowchart.name,
					SkipReason = $"Inherited, so it has to be migrated in '{prefabPath}'"
				});
			}

			string logMessage = $"Skipped {inherited.Count} inherited variable(s) on " +
				$"'{flowchart.name}' ({string.Join(", ", keys)}): they have to be " +
				$"migrated in '{prefabPath}'.";
			Debug.LogWarning(logMessage, flowchart);
		}
	}
}
