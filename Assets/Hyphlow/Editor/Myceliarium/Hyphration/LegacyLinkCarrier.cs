using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using LegacyVar = AtMycelia.Hyphlow.Variable;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Moves links to legacy variables into VariableReferences before any of those
	/// variables get destroyed. In a scene Hyphration has just opened, that hasn't had a
	/// chance to happen on its own yet.
	/// </summary>
	internal static class LegacyLinkCarrier
	{
		/// <summary>
		/// Takes all of a target's Flowcharts at once, since any of them can link to the
		/// variables of any other. Throws if a link couldn't be moved, as migrating would
		/// then lose it.
		/// </summary>
		public static void Carry(IReadOnlyList<Flowchart> flowcharts)
		{
			// A link is made out of its variable's ID, so every one needs one first
			foreach (Flowchart flowchartEl in flowcharts)
			{
				if (flowchartEl != null)
				{
					GiveLegacyVariablesIds(flowchartEl);
				}
			}

			List<Exception> failures = LegacyLinkQueue.Flush();
			// After the queue, since some commands read what it moves
			foreach (Flowchart flowchartEl in flowcharts)
			{
				ApplyToCommands(flowchartEl, failures);
			}

			if (failures.Count > 0)
			{
				string reasons = string.Join(" ", failures.Select(failure => failure.Message));
				string errorMessage = $"{failures.Count} variable link(s) couldn't be carried " +
					$"over: {reasons}";
				throw new InvalidOperationException(errorMessage, failures[0]);
			}

			foreach (Flowchart flowchart in flowcharts)
			{
				RecordOnPrefabInstance(flowchart);
			}
		}

		// Fungus never saved IDs, and links to its variables wait until they have one (see
		// Variable.CanBeLinkedTo). The Flowchart's manager hands them out, so that they can't
		// clash with what it gives its own variables.
		private static void GiveLegacyVariablesIds(Flowchart flowchart)
		{
			LegacyVar[] legacies = flowchart.GetComponents<LegacyVar>();
			// Only once every saved ID is in place, so that none gets handed out twice
			var legacyIds = new HashSet<byte>();
			foreach (LegacyVar legacy in legacies)
			{
				legacy.CarryOldItemId();
				legacyIds.Add(legacy.ItemId);
			}

			_ = flowchart.Variables; // Makes sure the manager is there, which Fungus had none of
			var manager = flowchart.GetComponent<VariableManagerComponent>();
			foreach (LegacyVar legacy in legacies)
			{
				if (legacy.ItemId != LegacyVar.InvalidID)
				{
					continue;
				}

				legacy.ItemId = manager.ReserveId(legacyIds);
				legacyIds.Add(legacy.ItemId);
				EditorUtility.SetDirty(legacy);
			}
		}

		// Commands bring themselves up to date as they're enabled, which inactive ones
		// never are
		private static void ApplyToCommands(Flowchart flowchart, List<Exception> failures)
		{
			if (flowchart == null)
			{
				return;
			}

			Command[] commands = flowchart.GetComponents<Command>();
			foreach (Command command in commands)
			{
				try
				{
					command.ApplyBackwardsCompatibility();
					EditorUtility.SetDirty(command);
				}
				catch (Exception e)
				{
					failures.Add(e);
				}
			}
		}

		// A prefab instance only saves the changes it's been told about
		private static void RecordOnPrefabInstance(Flowchart flowchart)
		{
			if (flowchart == null || !PrefabUtility.IsPartOfPrefabInstance(flowchart))
			{
				return;
			}

			IList<MonoBehaviour> components = flowchart.GetComponents<MonoBehaviour>();
			foreach (MonoBehaviour componentEl in components)
			{
				if (componentEl != null)
				{
					PrefabUtility.RecordPrefabInstancePropertyModifications(componentEl);
				}
			}
		}
	}
}
