using System;
using System.Collections.Generic;
using System.Reflection;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Scripting.APIUpdating;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// [SerializeReference] data names its type. If some other type's [MovedFrom] claims that
    /// name, Unity loads the data as that other type, and the Block holding it is lost. Only
    /// loading from disk shows it, so this checks the attributes themselves.
    /// </summary>
    public class HyphandlerNameClashTests
    {
        [Test]
        public void NoMovedFromClaimsAHyphandlersName()
        {
            var hyphandlerNames = new HashSet<string>();
            foreach (Type type in TypeCache.GetTypesDerivedFrom<Hyphandler>())
            {
                hyphandlerNames.Add(type.FullName);
            }

            var clashes = new List<string>();
            foreach (Type type in TypeCache.GetTypesWithAttribute<MovedFromAttribute>())
            {
                var attribute = type.GetCustomAttribute<MovedFromAttribute>(false);
                if (attribute == null)
                {
                    continue;
                }

                string claimed = OldFullName(type, attribute);
                if (claimed != type.FullName && hyphandlerNames.Contains(claimed))
                {
                    clashes.Add($"{type.FullName} claims {claimed}");
                }
            }

            Assert.IsEmpty(clashes, string.Join("; ", clashes));
        }

        // Unity doesn't expose what the attribute holds
        private static string OldFullName(Type type, MovedFromAttribute attribute)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            object data = typeof(MovedFromAttribute).GetField("data", flags).GetValue(attribute);

            string Read(string fieldName) => (string)data.GetType().GetField(fieldName, flags).GetValue(data);
            bool Changed(string fieldName) => (bool)data.GetType().GetField(fieldName, flags).GetValue(data);

            string oldNamespace = Changed("nameSpaceHasChanged") ? Read("nameSpace") : type.Namespace;
            string oldName = Changed("classHasChanged") ? Read("className") : type.Name;
            return string.IsNullOrEmpty(oldNamespace) ?
                oldName :
                $"{oldNamespace}.{oldName}";
        }
    }
}
