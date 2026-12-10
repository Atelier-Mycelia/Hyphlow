using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Where each migration goes in the order. Handlers come before variables because their
	/// settings can point at legacy Variable components, which the variable ones destroy.
	/// </summary>
	internal static class HyphrationOrder
	{
		public const int Handlers = 100;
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

		public static IReadOnlyList<IHyphrationMigrator> All => _all ??= Discover();

		private static IReadOnlyList<IHyphrationMigrator> Discover()
		{
			var found = new List<IHyphrationMigrator>();
			IList<Type> types = TypeCache.GetTypesDerivedFrom<IHyphrationMigrator>();
			foreach (Type type in types)
			{
				bool canInstantiate = !type.IsAbstract && !type.ContainsGenericParameters &&
					type.GetConstructor(Type.EmptyTypes) != null;
				if (!canInstantiate)
				{
					continue;
				}

				try
				{
					var instance = (IHyphrationMigrator)Activator.CreateInstance(type);
					found.Add(instance);
				}
				catch (Exception e)
				{
					string logMessage = $"[Hyphration] Couldn't create {type.FullName}: {e}";
					Debug.LogError(logMessage);
				}
			}

			// The name breaks ties, so the order doesn't depend on how types were found
			return found.OrderBy(migrator => migrator.Priority)
				.ThenBy(migrator => migrator.GetType().FullName, StringComparer.Ordinal)
				.ToList();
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
