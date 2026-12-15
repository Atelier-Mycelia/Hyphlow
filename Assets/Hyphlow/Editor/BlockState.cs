using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// A snapshot of everything about a Block that editing can change: its settings, its Event
    /// Handler, and each of its commands, down to their fields. It works through <see cref="IBlock"/>,
    /// so any kind of Block can be captured.
    ///
    /// Comparing two snapshots (or one against the Block it came from) by value is how the
    /// BlockWindow knows whether there are real edits to apply, instead of guessing from events
    /// like a field being bound or a value being set to what it already was.
    /// </summary>
    public sealed class BlockState
    {
        /// <summary>
        /// The Block this was captured from.
        /// </summary>
        public IBlock Source { get; }

        private readonly string _settings;
        private readonly string _handler;
        private readonly string _blockData;
        private readonly List<string> _commands;

        private BlockState(IBlock source, string settings, string handler, string blockData,
            List<string> commands)
        {
            Source = source;
            _settings = settings;
            _handler = handler;
            _blockData = blockData;
            _commands = commands;
        }

        public static BlockState Capture(IBlock block)
        {
            string settings = DescribeSettings(block);
            string handler = DescribeHandler(block.EventHandler);
            // Hyphommands and Hyphandlers live inside the Block, so for a Block that Unity
            // serializes, this covers them to the last field
            string blockData = DescribeData(block);

            var cmdDescriptions = new List<string>();
            IReadOnlyList<ICommand> list = block.CommandList;
            for (int i = 0; i < list.Count; i++)
            {
                var cmd = list[i];
                var cmdDesc = DescribeCommand(cmd);
                cmdDescriptions.Add(cmdDesc);
            }

            return new BlockState(block, settings, handler, blockData, cmdDescriptions);
        }

        /// <summary>
        /// True if the two snapshots hold the same values, whatever Blocks they came from.
        /// </summary>
        public bool Matches(BlockState other)
        {
            if (other == null ||
                _settings != other._settings ||
                _handler != other._handler ||
                _blockData != other._blockData ||
                _commands.Count != other._commands.Count)
            {
                return false;
            }

            for (int i = 0; i < _commands.Count; i++)
            {
                if (_commands[i] != other._commands[i])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Whether the Block I was captured from has changed since.
        /// </summary>
        public bool DiffersFromSource()
        {
            return UnityNull.IsAlive(Source) && !Matches(Capture(Source));
        }

        #region Describing

        private static string DescribeSettings(IBlock block)
        {
            return $"{block.BlockName}|{block.Description}|{block.Scope}|{block.IncludeInSaves}|" +
                $"{block.LoadPriority}|{block.Tint}|{block.UseCustomTint}|{block.Enabled}";
        }

        private static string DescribeHandler(IEventHandler handler)
        {
            if (handler == null)
            {
                return "";
            }

            return handler.GetType().FullName + "|" + DescribeData(handler);
        }

        private static string DescribeCommand(ICommand command)
        {
            if (UnityNull.IsNullOrDestroyed(command))
            {
                return "<missing>";
            }

            return $"{command.GetType().FullName}|{command.ItemId}|{command.Enabled}|" +
                $"{command.IndentLevel}|{DescribeData(command)}";
        }

        /// <summary>
        /// The serialized values of an object: what Unity would save for components, and
        /// what JsonUtility makes of plain C# objects.
        /// </summary>
        private static string DescribeData(object target)
        {
            if (target is UnityObj unityObject)
            {
                return unityObject != null ?
                    DescribeSerialized(unityObject) :
                    "<destroyed>";
            }

            return target != null ?
                JsonUtility.ToJson(target) :
                "";
        }

        private static string DescribeSerialized(UnityObj target)
        {
            using (var serialized = new SerializedObject(target))
            {
                var text = new StringBuilder();
                SerializedProperty property = serialized.GetIterator();
                bool enterChildren = true;
                while (property.Next(enterChildren))
                {
                    // Generic covers lists and nested classes; ManagedReference is a
                    // [SerializeReference] value, whose own fields come next
                    enterChildren = property.propertyType == SerializedPropertyType.Generic ||
                        property.propertyType == SerializedPropertyType.ManagedReference;

                    // The m_ ones are Unity's own bookkeeping (script, hide flags...), which
                    // components change by themselves
                    if (property.name.StartsWith("m_"))
                    {
                        enterChildren = false;
                        continue;
                    }

                    text.Append(property.propertyPath).Append('=')
                        .Append(ValueOf(property)).Append(';');
                }

                return text.ToString();
            }
        }

        private static string ValueOf(SerializedProperty property)
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.Character:
                case SerializedPropertyType.ArraySize:
                    return property.longValue.ToString();
                case SerializedPropertyType.Enum:
                    return property.enumValueIndex.ToString();
                case SerializedPropertyType.Boolean:
                    return property.boolValue.ToString();
                case SerializedPropertyType.Float:
                    return property.doubleValue.ToString("R");
                case SerializedPropertyType.String:
                    return property.stringValue;
                case SerializedPropertyType.ObjectReference:
                    return property.objectReferenceValue != null ?
                        property.objectReferenceValue.GetInstanceID().ToString() :
                        "null";
                case SerializedPropertyType.Color:
                    return property.colorValue.ToString();
                case SerializedPropertyType.Vector2:
                    return property.vector2Value.ToString();
                case SerializedPropertyType.Vector3:
                    return property.vector3Value.ToString();
                case SerializedPropertyType.Vector4:
                    return property.vector4Value.ToString();
                case SerializedPropertyType.Vector2Int:
                    return property.vector2IntValue.ToString();
                case SerializedPropertyType.Vector3Int:
                    return property.vector3IntValue.ToString();
                case SerializedPropertyType.Rect:
                    return property.rectValue.ToString();
                case SerializedPropertyType.Bounds:
                    return property.boundsValue.ToString();
                case SerializedPropertyType.Quaternion:
                    return property.quaternionValue.ToString();
                case SerializedPropertyType.ManagedReference:
                    return property.managedReferenceFullTypename;
                case SerializedPropertyType.Generic:
                    return "";
                default:
                    return property.propertyType.ToString();
            }
        }

        #endregion Describing
    }
}
