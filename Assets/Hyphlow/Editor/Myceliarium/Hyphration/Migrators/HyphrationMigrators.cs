using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Where each migration goes in the order. Handlers and Commands come before variables because their
	/// settings can point at legacy Variable components, which the variable ones destroy.
	/// </summary>
	internal static class HyphrationOrder
	{
		public const int Handlers = 100;
		public const int Commands = 150;
		public const int LegacyVariables = 200;
		public const int Numbers = 300;
		public const int Vectors = 400;
	}

	/// <summary>
	/// One instance of every <see cref="IHyphrationMigrator"/>, in the order they run.
	/// </summary>
	internal static class HyphrationMigrators
	{
		// Assembly reloads clear this, so new implementors get picked up
		private static IReadOnlyList<IHyphrationMigrator> _all;

		public static IReadOnlyList<IHyphrationMigrator> All => _all ??= DiscoverMigrators();

		private static IReadOnlyList<IHyphrationMigrator> DiscoverMigrators()
		{
			var found = new List<IHyphrationMigrator>();
			IList<Type> types = TypeCache.GetTypesDerivedFrom<IHyphrationMigrator>();
			foreach (Type typeEl in types)
			{
				bool canInstantiate = !typeEl.IsAbstract && !typeEl.ContainsGenericParameters &&
					typeEl.GetConstructor(Type.EmptyTypes) != null;
				if (!canInstantiate)
				{
					continue;
				}

				try
				{
					var instance = (IHyphrationMigrator)Activator.CreateInstance(typeEl);
					found.Add(instance);
				}
				catch (Exception e)
				{
					string logMessage = $"[Hyphration] Couldn't create {typeEl.FullName}: {e}";
					Debug.LogError(logMessage);
				}
			}

			// The name breaks ties, so the order doesn't depend on how types were found
			return found.OrderBy(migrator => migrator.Priority)
				.ThenBy(migrator => migrator.GetType().FullName, StringComparer.Ordinal)
				.ToList();
		}
	
		/// <summary>
		/// Runs every migrator that applies to Variable Sets, in order.
		/// </summary>
		public static void Migrate(VariableSet set, HyphrationLogEntry entry)
		{	
			var setMigrators = Of<IVariableSetMigrator>();
			foreach (IVariableSetMigrator migrator in setMigrators)
			{
				migrator.Migrate(set, entry);
			}
		}

		/// <summary>
		/// Runs every migrator that applies to Flowcharts, in order.
		/// </summary>
		public static void Migrate(Flowchart flowchart, HyphrationLogEntry entry)
		{
			Migrate(new[] { flowchart }, entry);
		}

		/// <summary>
		/// For all the Flowcharts of a scene or prefab, which can link to each other. Each
		/// migrator is done with every one of them before the next starts.
		/// </summary>
		public static void Migrate(IReadOnlyList<Flowchart> fcsToMigrate, HyphrationLogEntry entry)
		{
			LegacyLinkCarrier.Carry(fcsToMigrate);

			var fcMigrators = Of<IFlowchartMigrator>();
			foreach (IFlowchartMigrator migrator in fcMigrators)
			{
				foreach (Flowchart flowchart in fcsToMigrate)
				{
					migrator.Migrate(flowchart, entry);
				}
			}
		}

		public static int CountMigratable(VariableSet set)
		{
			return Of<IVariableSetMigrator>()
			.Sum(migrator => migrator.CountMigratable(set));
		}

		public static int CountMigratable(Flowchart flowchart)
		{
			return Of<IFlowchartMigrator>()
			.Sum(migrator => migrator.CountMigratable(flowchart));
		}

		/// <summary>
		/// Those of the given kind, still in the order they run.
		/// </summary>
		public static IEnumerable<T> Of<T>() where T : IHyphrationMigrator
		{
			return All.OfType<T>();
		}
	}
}
