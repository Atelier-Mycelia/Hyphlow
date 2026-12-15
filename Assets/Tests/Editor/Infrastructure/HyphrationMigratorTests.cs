using System.Collections.Generic;
using System.Linq;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.MyceliariumInt;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace VScriptingTests.Infrastructure
{
	/// <summary>
	/// Covers Hyphration's migrators, and the runner that applies them to Variable Sets.
	/// </summary>
	public class HyphrationMigratorTests
	{
		[Test]
		public void Runner_MigratesOneSetPerStep_AndSavesIt()
		{
			string path = $"Assets/_HyphrationRunnerTemp_{System.Guid.NewGuid():N}.asset";
			try
			{
				var set = ScriptableObject.CreateInstance<VariableSet>();
				var speed = new FloatMuscariable { Key = "speed" };
				speed.Init(0.4f);
				set.AddVariable(speed);
				AssetDatabase.CreateAsset(set, path);

				var target = new HyphrationTarget
				{
					Kind = HyphrationTargetKind.VariableSet,
					Path = path,
					DisplayName = "Temp"
				};
				var log = new List<HyphrationLogEntry>();
				var run = HyphrationRunner.Run(new[] { target, target }, log);

				Assert.IsTrue(run.MoveNext());
				Assert.AreEqual(0, log.Count, "Nothing is done before the first pause");
				Assert.IsTrue(run.MoveNext());
				Assert.AreEqual(1, log.Count);
				Assert.IsFalse(run.MoveNext());

				Assert.AreEqual(1, log[0].MigratedCount);
				Assert.AreEqual(0, log[1].MigratedCount);
				Assert.IsFalse(EditorUtility.IsDirty(set));
			}
			finally
			{
				AssetDatabase.DeleteAsset(path);
			}
		}

		[Test]
		public void LegacyVariables_KeepTheirListOrder_EvenWhenTheComponentsDiffer()
		{
			var holder = new GameObject("HyphrationMigratorTests_Legacy");
			try
			{
				var flowchart = holder.AddComponent<Flowchart>();
				var first = holder.AddComponent<StringVariable>();
				first.Key = "first";
				var second = holder.AddComponent<StringVariable>();
				second.Key = "second";

				var manager = holder.GetComponent<VariableManagerComponent>();
				var serialized = new SerializedObject(manager);
				var list = serialized.FindProperty("_variableManager._legacyVariables");
				list.arraySize = 2;
				list.GetArrayElementAtIndex(0).objectReferenceValue = second;
				list.GetArrayElementAtIndex(1).objectReferenceValue = first;
				serialized.ApplyModifiedPropertiesWithoutUndo();
				manager.Refresh();

				new LegacyVariableMigrator().Migrate(flowchart, new HyphrationLogEntry());

				CollectionAssert.AreEqual(new[] { "second", "first" },
					flowchart.Variables.Select(variable => variable.Key).ToArray());
			}
			finally
			{
				Object.DestroyImmediate(holder);
			}
		}

		[Test]
		public void RemovingADuplicate_RedirectsReferencesOnInactiveChildObjectsToo()
		{
			var holder = new GameObject("HyphrationMigratorTests_Parent");
			try
			{
				// What an earlier automatic migration leaves: a Muscariable, and the legacy
				// component it was made from, under another id
				var flowchart = holder.AddComponent<Flowchart>();
				Muscariable existing = flowchart.AddNewVariableOfContentType<string>("name", "Ann",
					AccessScope.Public);
				var legacy = holder.AddComponent<StringVariable>();
				legacy.Key = "name";
				legacy.Value = "Ann";
				legacy.Scope = AccessScope.Public;
				legacy.ItemId = (byte)(existing.ItemId + 8);

				var child = new GameObject("Child");
				child.transform.SetParent(holder.transform);
				child.AddComponent<Flowchart>();
				var command = child.AddComponent<AtMycelia.Hyphlow.Legacy.SetVariable>();
				var serialized = new SerializedObject(command);
				serialized.FindProperty("_anyVar._varRef._owningSource").objectReferenceValue = flowchart;
				serialized.FindProperty("_anyVar._varRef._itemId").intValue = legacy.ItemId;
				serialized.ApplyModifiedPropertiesWithoutUndo();
				child.SetActive(false);

				var entry = new HyphrationLogEntry();
				new LegacyVariableMigrator().Migrate(flowchart, entry);

				Assert.AreEqual(HyphrationMigration.DuplicateKind, entry.Migrations[0].Kind,
					"The component should have been seen as a duplicate");
				serialized.Update();
				Assert.AreEqual(existing.ItemId,
					serialized.FindProperty("_anyVar._varRef._itemId").intValue);
			}
			finally
			{
				Object.DestroyImmediate(holder);
			}
		}

		[Test]
		public void SupersededVariables_AreReplacedWhereTheyWere()
		{
			var holder = new GameObject("HyphrationMigratorTests_Numbers");
			try
			{
				var flowchart = holder.AddComponent<Flowchart>();
				flowchart.AddNewVariableOfContentType(typeof(string), "first");
				flowchart.AddNewVariableOfContentType(typeof(float), "speed");
				flowchart.AddNewVariableOfContentType(typeof(string), "last");

				new NumberMigrator().Migrate(flowchart, new HyphrationLogEntry());

				CollectionAssert.AreEqual(new[] { "first", "speed", "last" },
					flowchart.Variables.Select(variable => variable.Key).ToArray());
				Assert.IsInstanceOf<NumberMuscariable>(flowchart.Variables[1]);
			}
			finally
			{
				Object.DestroyImmediate(holder);
			}
		}

		[Test]
		public void VariableSetMigrators_AreFoundInTheOrderTheyRun()
		{
			var types = HyphrationMigrators.Of<IVariableSetMigrator>()
				.Select(migrator => migrator.GetType())
				.ToList();

			CollectionAssert.AreEqual(new[]
			{
				typeof(NumberMigrator),
				typeof(VectorMigrator)
			}, types);
		}

		[Test]
		public void VariableSetMigrators_ConvertASet_AndDescribeEachItemInTheEntry()
		{
			var set = ScriptableObject.CreateInstance<VariableSet>();
			try
			{
				var speed = new FloatMuscariable { Key = "speed" };
				speed.Init(0.4f);
				set.AddVariable(speed);
				var direction = new VectorTwoMuscariable { Key = "direction" };
				direction.Init(Vector2.up);
				set.AddVariable(direction);

				var entry = new HyphrationLogEntry();
				foreach (var migrator in HyphrationMigrators.Of<IVariableSetMigrator>())
				{
					migrator.Migrate(set, entry);
				}

				Assert.AreEqual(2, entry.MigratedCount);
				Assert.IsTrue(set.Variables.Any(variable => variable is NumberMuscariable));
				Assert.IsTrue(set.Variables.Any(variable => variable is VectorMuscariable));
				Assert.IsTrue(HyphrationMigrators.Of<IVariableSetMigrator>()
					.All(migrator => migrator.CountMigratable(set) == 0));
			}
			finally
			{
				Object.DestroyImmediate(set);
			}
		}
	}
}
