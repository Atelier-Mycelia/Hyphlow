using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// Builds a Flowchart holding one of every Command, Event Handler and variable type, for
    /// eyeballing them in the editor. Uses the current kinds (Hyphommands, Hyphandlers,
    /// Muscariables) wherever one exists, and falls back to the legacy MonoBehaviour kind
    /// only for types that have no current twin yet.
    /// </summary>
    public static class GenerateEverythingMenuItem
    {
        [MenuItem("Tools/Atelier Mycelia/Hyphlow/Utilities/Generate Everything Flowchart")]
        public static void GenerateEverythingFlowchart()
        {
            var newGO = new GameObject("Flowchart w/ EVERYTHING");
            var flow = newGO.AddComponent<Flowchart>();

            var blockPos = Vector2.zero;
            var blockPosStep = new Vector2(0, 60);

            //adding a block for all event handlers
            foreach (Type eventHandlerType in PickEventHandlerTypes())
            {
                var block = flow.CreateBlock(blockPos);
                blockPos += blockPosStep;

                block.BlockName = eventHandlerType.Name;
                block.EventHandler = CreateHandler(eventHandlerType, newGO, block);
            }

            //reset head
            blockPos = new Vector2(200, 0);

            //adding a block for each category, fill it with its commands
            var blockComCats = new Dictionary<string, IBlock>();
            foreach (Type commandType in PickCommandTypes())
            {
                var commandTypeAttr = commandType.GetCustomAttributes(typeof(CommandInfoAttribute), false)[0] as CommandInfoAttribute;

                blockComCats.TryGetValue(commandTypeAttr.Category, out IBlock targetBlock);
                if (targetBlock == null)
                {
                    targetBlock = flow.CreateBlock(blockPos);
                    blockPos += blockPosStep;

                    targetBlock.BlockName = commandTypeAttr.Category;
                    blockComCats[commandTypeAttr.Category] = targetBlock;
                }

                ICommand newCommand = CreateCommand(commandType, newGO);
                if (newCommand != null)
                {
                    targetBlock.Add(newCommand, true);
                }
            }

            //add all variable types
            foreach (Type contentType in PickVariableContentTypes())
            {
                flow.AddNewVariableOfContentType(contentType, contentType.Name);
            }
        }

        /// <summary>
        /// One type per (category, name): the Hyphandler if there is one, else the legacy
        /// EventHandler.
        /// </summary>
        private static IEnumerable<Type> PickEventHandlerTypes()
        {
            var picked = new Dictionary<(string, string), Type>();
            foreach (Type type in TypeCache.GetTypesWithAttribute<EventHandlerInfoAttribute>())
            {
                if (type.IsAbstract)
                {
                    continue;
                }

                var info = (EventHandlerInfoAttribute)Attribute.GetCustomAttribute(type,
                    typeof(EventHandlerInfoAttribute), false);
                var key = (info.Category, info.EventHandlerName);

                bool replacesLegacyPick = picked.TryGetValue(key, out Type existing) &&
                    typeof(Hyphandler).IsAssignableFrom(type) &&
                    !typeof(Hyphandler).IsAssignableFrom(existing);
                if (!picked.ContainsKey(key) || replacesLegacyPick)
                {
                    picked[key] = type;
                }
            }

            return picked.Values;
        }

        private static IEventHandler CreateHandler(Type handlerType, GameObject owner, IBlock block)
        {
            if (typeof(Hyphandler).IsAssignableFrom(handlerType))
            {
                // The Block's EventHandler setter assigns the handler's ParentBlock
                return (Hyphandler)Activator.CreateInstance(handlerType);
            }

            var legacyHandler = owner.AddComponent(handlerType) as EventHandler;
            legacyHandler.ParentBlock = block;
            return legacyHandler;
        }

        /// <summary>
        /// One type per (category, name): the Hyphommand if there is one, else the legacy
        /// Command.
        /// </summary>
        private static IEnumerable<Type> PickCommandTypes()
        {
            var picked = new Dictionary<(string, string), Type>();
            foreach (Type type in TypeCache.GetTypesWithAttribute<CommandInfoAttribute>())
            {
                if (type.IsAbstract)
                {
                    continue;
                }

                var info = (CommandInfoAttribute)Attribute.GetCustomAttribute(type,
                    typeof(CommandInfoAttribute), false);
                var key = (info.Category, info.CommandName);

                bool replacesLegacyPick = picked.TryGetValue(key, out Type existing) &&
                    typeof(Hyphommand).IsAssignableFrom(type) &&
                    !typeof(Hyphommand).IsAssignableFrom(existing);
                if (!picked.ContainsKey(key) || replacesLegacyPick)
                {
                    picked[key] = type;
                }
            }

            return picked.Values;
        }

        private static ICommand CreateCommand(Type commandType, GameObject owner)
        {
            if (typeof(Hyphommand).IsAssignableFrom(commandType))
            {
                return (Hyphommand)Activator.CreateInstance(commandType);
            }

            return owner.AddComponent(commandType) as Command;
        }

        /// <summary>
        /// Content types that have a Muscariable. Legacy Variable components with no Muscariable
        /// twin are left out, since they'd only be migrated away anyway.
        /// </summary>
        private static IEnumerable<Type> PickVariableContentTypes()
        {
            var picked = new List<Type>();
            foreach (Type type in TypeCache.GetTypesWithAttribute<VariableInfoAttribute>())
            {
                bool isMuscariable = typeof(Muscariable).IsAssignableFrom(type);
                if (type.IsAbstract || !isMuscariable)
                {
                    continue;
                }

                var info = (VariableInfoAttribute)Attribute.GetCustomAttribute(type,
                    typeof(VariableInfoAttribute), false);
                if (!picked.Contains(info.ContentType))
                {
                    picked.Add(info.ContentType);
                }
            }

            return picked;
        }
    }

}
