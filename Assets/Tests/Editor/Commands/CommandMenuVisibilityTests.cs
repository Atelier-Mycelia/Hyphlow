using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using NUnit.Framework;
using UnityEditor;

namespace VScriptingTests.Commands
{
    /// <summary>
    /// A legacy Command with a successor is left out of the Add Command menus, which offer the
    /// successor under the same name instead.
    /// </summary>
    public class CommandMenuVisibilityTests
    {
        [Test]
        public void LegacyCommandsWithASuccessor_AreHidden()
        {
            foreach (Type legacy in SuccessorsByLegacyType().Keys)
            {
                foreach (CommandInfoAttribute info in InfosOf(legacy))
                {
                    Assert.IsFalse(info.VisibleToUser, $"{legacy.FullName} as {info.CommandName}");
                }
            }
        }

        [Test]
        public void Successors_TakeOverEveryMenuEntryOfWhatTheyReplace()
        {
            var menu = BlockEditor
                .GetFilteredCommandInfoAttribute(BlockWindow.AllInstantiatableCmdTypes())
                .ToDictionary(pair => MenuPathOf(pair.Value));

            foreach (KeyValuePair<Type, Type> replacement in SuccessorsByLegacyType())
            {
                foreach (CommandInfoAttribute info in InfosOf(replacement.Key))
                {
                    string path = MenuPathOf(info);
                    Assert.IsTrue(menu.ContainsKey(path), $"Nothing is listed as {path}");
                    Assert.AreEqual(replacement.Value, menu[path].Key, path);
                    Assert.IsTrue(menu[path].Value.VisibleToUser, path);
                }
            }
        }

        // Otherwise there'd be no way to add it
        [Test]
        public void LegacyCommandsWithoutASuccessor_StayVisible()
        {
            IDictionary<Type, Type> successors = SuccessorsByLegacyType();
            var others = TypeCache.GetTypesDerivedFrom<Command>()
                .Where(type => !type.IsAbstract && type.Namespace == "AtMycelia.Hyphlow.Legacy" &&
                    !successors.ContainsKey(type));

            foreach (Type type in others)
            {
                foreach (CommandInfoAttribute info in InfosOf(type))
                {
                    Assert.IsTrue(info.VisibleToUser, type.FullName);
                }
            }
        }

        private static IEnumerable<CommandInfoAttribute> InfosOf(Type type)
        {
            return type.GetCustomAttributes<CommandInfoAttribute>(false);
        }

        private static string MenuPathOf(CommandInfoAttribute info)
        {
            return $"{info.Category}/{info.CommandName}";
        }

        // What Hyphration converts is what counts as having a successor
        private static IDictionary<Type, Type> SuccessorsByLegacyType()
        {
            var conversions = (IDictionary)typeof(LegacyCommandConverter)
                .GetField("Conversions", BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);

            var result = new Dictionary<Type, Type>();
            foreach (DictionaryEntry entry in conversions)
            {
                FieldInfo successor = entry.Value.GetType().GetField("Hyphommand");
                result.Add((Type)entry.Key, (Type)successor.GetValue(entry.Value));
            }

            foreach (Type type in TypeCache.GetTypesWithAttribute<PassesTorchToAttribute>())
            {
                result[type] = type.GetCustomAttribute<PassesTorchToAttribute>(false).Successor;
            }

            Assert.IsNotEmpty(result);
            return result;
        }
    }
}
