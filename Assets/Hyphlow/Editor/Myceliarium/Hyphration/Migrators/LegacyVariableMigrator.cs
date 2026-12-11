using System;
using System.Collections.Generic;
using System.Linq;
using AtMycelia.Hyphlow.EditorExt;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;
using LegacyVar = AtMycelia.Hyphlow.Variable;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Legacy (Fungus-style) Variable components become Muscariables, keeping their key, id,
	/// scope and value so that anything pointing at them by id keeps working. Only Flowcharts
	/// have these, since Variable Sets are ScriptableObjects and can't hold components.
	/// </summary>
	internal sealed class LegacyVariableMigrator : IFlowchartMigrator
	{
		public int Priority => HyphrationOrder.LegacyVariables;

		public int CountMigratable(Flowchart flowchart)
		{
			int result = 0;

			if (flowchart != null)
			{
				IList<LegacyVar> ordered = InListOrder(flowchart);
				result = ordered.Count(IsOutsidePrefabInstance);
			}

			return result;
		}

		// Each conversion gets appended, so going by the list (rather than by the order 
		// the components were added in) keeps the variables where the user had them. Components
		// the list doesn't have go last.
		private static IList<LegacyVar> InListOrder(Flowchart flowchart)
		{
			IList<LegacyVar> legacies = flowchart.GetComponents<LegacyVar>();
			// ^In the order the components were added in

			IReadOnlyList<IVariable> registeredVars = flowchart.Variables;
			// ^Has the order we want

			IOrderedEnumerable<LegacyVar> ordered = legacies.OrderBy(ByMatchingIndex);
			int ByMatchingIndex(LegacyVar legacy)
			{
				int index = MigratorUtils.IndexOfReference(registeredVars, legacy);
				bool alreadyRegistered = index >= 0;
				int result = alreadyRegistered ?
				index :
				int.MaxValue;
				return result;
			}

			LegacyVar[] inFormatWeWant = ordered.ToArray();
			return inFormatWeWant;
		}

		private static bool IsOutsidePrefabInstance(LegacyVar legacy)
		{
			return !PrefabUtility.IsPartOfPrefabInstance(legacy);
		}

		public void Migrate(Flowchart flowchart, HyphrationLogEntry entry)
		{
			if (flowchart == null)
			{
				return;
			}

			bool changedAnything = false;
			IList<LegacyVar> orderedLegacies = InListOrder(flowchart);
			foreach (LegacyVar legacy in orderedLegacies)
			{
				// A scene can't remove components that belong to a prefab
				if (PrefabUtility.IsPartOfPrefabInstance(legacy))
				{
					ReportPrefabOwned(flowchart, legacy, entry);
					continue;
				}

				Replace(flowchart, legacy, entry);
				changedAnything = true;
			}

			if (changedAnything)
			{
				MigratorUtils.MarkVariablesDirty(flowchart);
			}
		}

		private static void ReportPrefabOwned(Flowchart flowchart, LegacyVar legacy,
			HyphrationLogEntry entry)
		{
			string logMessage = $"Skipped legacy variable '{legacy.Key}' on " +
				$"'{flowchart.name}': it belongs to a prefab instance, so it has to be " +
				"migrated in the prefab itself.";
			Debug.LogWarning(logMessage, legacy);
			var skippedMigration = new HyphrationMigration
			{
				Key = legacy.Key,
				FromType = legacy.GetType().Name,
				Source = flowchart.name,
				SkipReason = "It belongs to a prefab instance, so it has to be " +
					"migrated in the prefab itself"
			};
			entry.Migrations.Add(skippedMigration);
		}

		private static void Replace(Flowchart flowchart, LegacyVar legacy, HyphrationLogEntry entry)
		{
			// Removed first, so the new variable can take its ID and key
			flowchart.RemoveVariable(legacy);
			Muscariable converted = ToCurrentMuscariable(legacy);

			// An earlier automatic migration may have already made a Muscariable out of
			// this component and left the component behind. Adding another would only
			// duplicate it under a new key.
			Muscariable existing = FindEquivalent(flowchart.Variables, converted);
			bool dupeFound = existing != null;
			if (!dupeFound)
			{
				flowchart.AddVariable(converted);
				var newMigration = HyphrationMigration.ConversionSuccess(legacy, converted, flowchart.name);
				entry.Migrations.Add(newMigration);
			}
			else
			{
				if (legacy.ItemId != LegacyVar.InvalidID && legacy.ItemId != existing.ItemId)
				{
					RedirectReferences(flowchart, legacy.ItemId, existing.ItemId);
				}

				HyphrationMigration duplicate =
					HyphrationMigration.ConversionSuccess(legacy, existing, flowchart.name);
				duplicate.Kind = HyphrationMigration.DuplicateKind;
				entry.Migrations.Add(duplicate);
			}

			UnityObj.DestroyImmediate(legacy);
		}

		// Straight to the current type (an integer to a Number, say), so that each variable
		// shows up in the log once
		private static Muscariable ToCurrentMuscariable(LegacyVar legacy)
		{
			Muscariable converted = legacy.ToMuscariable();
			// The saved value is what it would've started with, had it never been migrated
			converted.Init(converted.BoxedValue);

			return SupersededVariableMigrator.UpToDate(converted);
		}

		// Compared as the types they'd end up as, since the existing one may not have been
		// superseded yet
		private static Muscariable FindEquivalent(IReadOnlyList<IVariable> variables,
			Muscariable candidate)
		{
			foreach (IVariable variableEl in variables)
			{
				if (variableEl is not Muscariable existing)
				{
					continue;
				}

				bool sameKey = string.Equals(existing.Key, candidate.Key,
					StringComparison.OrdinalIgnoreCase);
				bool sameScope = existing.Scope == candidate.Scope;
				if (!sameKey || !sameScope)
				{
					continue;
				}

				Muscariable comparable = SupersededVariableMigrator.UpToDate(existing);
				bool sameType = comparable.GetType() == candidate.GetType();
				bool sameValue = Equals(comparable.BoxedValue, candidate.BoxedValue);
				if (sameType && sameValue)
				{
					return existing;
				}
			}

			return null;
		}

		/// <summary>
		/// Points every variable reference on the Flowchart that used the removed component's
		/// ID at the Muscariable that took its place.
		/// </summary>
		private static void RedirectReferences(Flowchart flowchart, byte oldId, byte newId)
		{
			var componentsFound = flowchart.GetComponentsInChildren<Component>(true);
			// ^Why not use regular GetComponents? Because unlike the legacy variables
			// themselves, references to them can be on child objects (a nested
			// Flowchart's Command using its parent's variable, say). 
			// Inactive ones included.
			foreach (Component component in componentsFound)
			{
				if (component == null) // Might've been destroyed
				{
					continue;
				}

				var serialized = new SerializedObject(component);
				bool changed = false;
				SerializedProperty property = serialized.GetIterator();
				while (property.Next(true))
				{
					bool isRefProperty = property.propertyType == SerializedPropertyType.Generic &&
						property.type == nameof(VariableReference);
					if (!isRefProperty)
					{
						continue;
					}

					SerializedProperty id = property.FindPropertyRelative("_itemId");
					SerializedProperty owner = property.FindPropertyRelative("_owningSource");
					bool refPointsToSomething = id != null && owner != null;
					if (refPointsToSomething && id.intValue == oldId &&
						owner.objectReferenceValue == flowchart)
					{
						id.intValue = newId;
						changed = true;
					}
				}

				if (changed)
				{
					serialized.ApplyModifiedPropertiesWithoutUndo();
				}
			}
		}
	}
}
