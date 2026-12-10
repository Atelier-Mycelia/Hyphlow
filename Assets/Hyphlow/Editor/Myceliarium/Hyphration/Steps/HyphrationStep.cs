using AtMycelia.Hyphlow.EditorExt;
using System;
using System.Collections.Generic;
using UnityEditor;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
    /// <summary>
    /// One kind of conversion Hyphration does on a Flowchart (or Variable Set). The runner
    /// finds every subclass and runs them in ascending <see cref="Priority"/>, so what has to
    /// happen before what is decided in one place (<see cref="HyphrationOrder"/>). Same
    /// convention as CommonLib's maintenance modules, but these run on demand for one target
    /// at a time and report what they did, which that runner has no room for.
    /// </summary>
    internal abstract class HyphrationStep
    {
        public abstract int Priority { get; }

        public abstract string Name { get; }

        /// <summary>
        /// Converts what this step is about on the Flowchart. Returns how many items it
        /// converted, and describes each one in <paramref name="migrations"/>.
        /// </summary>
        public abstract int Migrate(Flowchart flowchart, bool recordUndo,
            List<LegacyVariableConverter.Migration> migrations);

        public abstract int CountMigratable(Flowchart flowchart);

        /// <summary>
        /// Variable Sets are ScriptableObjects, so only the steps that deal with variables
        /// have anything to do with them.
        /// </summary>
        public virtual int MigrateSet(VariableSet set,
            List<LegacyVariableConverter.Migration> migrations)
        {
            return 0;
        }

        public virtual int CountMigratable(VariableSet set)
        {
            return 0;
        }
    }

    /// <summary>
    /// Where each step goes in the order. Handlers come before variables because their
    /// settings can point at legacy Variable components, which the variable steps destroy.
    /// </summary>
    internal static class HyphrationOrder
    {
        public const int Handlers = 100;
        public const int LegacyVariables = 200;
        public const int Numbers = 300;
        public const int Vectors = 400;
    }

    /// <summary>
    /// Every <see cref="HyphrationStep"/>, in the order they run.
    /// </summary>
    internal static class HyphrationSteps
    {
        private static IReadOnlyList<HyphrationStep> _all;

        public static IReadOnlyList<HyphrationStep> All => _all ??= Discover();

        private static IReadOnlyList<HyphrationStep> Discover()
        {
            var steps = new List<HyphrationStep>();
            IList<Type> stepTypes = TypeCache.GetTypesDerivedFrom<HyphrationStep>();
            foreach (Type type in stepTypes)
            {
                bool validToInstantiate = !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) != null;
                if (validToInstantiate)
                {
                    HyphrationStep stepInstance = (HyphrationStep)Activator.CreateInstance(type);
                    steps.Add(stepInstance);
                }
            }

            // List.Sort isn't stable, and two steps may share a priority
            var ordered = new List<HyphrationStep>(steps.Count);
            foreach (HyphrationStep currentStep in steps)
            {
                int beforeAnother = ordered.FindIndex(other => other.Priority > currentStep.Priority);
                int theEnd = ordered.Count;
                int whereToPutIt = beforeAnother < 0 ? 
                theEnd : 
                beforeAnother;
                ordered.Insert(whereToPutIt, currentStep);
            }

            return ordered;
        }


        /// <summary>
        /// Runs every step on the Flowchart, in order. Returns how many items were converted
        /// in all.
        /// </summary>
        public static int MigrateFlowchart(Flowchart flowchart, bool recordUndo,
            List<LegacyVariableConverter.Migration> migrations)
        {
            int total = 0;
            IReadOnlyList<HyphrationStep> steps = All;
            for (int i = 0; i < steps.Count; i++)
            {
                HyphrationStep currentStep = steps[i];
                total += currentStep.Migrate(flowchart, recordUndo, migrations);
            }
            return total;
        }

        public static int CountMigratable(Flowchart flowchart)
        {
            int total = 0;
            IReadOnlyList<HyphrationStep> steps = All;
            for (int i = 0; i < steps.Count; i++)
            {
                HyphrationStep currentStep = steps[i];
                total += currentStep.CountMigratable(flowchart);
            }
            return total;
        }

        public static int MigrateSet(VariableSet set,
            List<LegacyVariableConverter.Migration> migrations)
        {
            int total = 0;
            IReadOnlyList<HyphrationStep> steps = All;
            for (int i = 0; i < steps.Count; i++)
            {
                HyphrationStep currentStep = steps[i];
                total += currentStep.MigrateSet(set, migrations);
            }
            return total;
        }

        public static int CountMigratable(VariableSet set)
        {
            int total = 0;
            IReadOnlyList<HyphrationStep> steps = All;
            for (int i = 0; i < steps.Count; i++)
            {
                HyphrationStep currentStep = steps[i];
                total += currentStep.CountMigratable(set);
            }
            return total;
        }
    }
}
