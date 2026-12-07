using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow.EditorExt
{
    public class BlockClipboardEntry
    {
        private readonly string _blockName;
        private readonly IList<SerializedPropertySnapshot> _blockPropertySnapshots = new List<SerializedPropertySnapshot>();
        protected IList<ClipboardObject> _commands = new List<ClipboardObject>();
        protected ClipboardObject _eventHandler = null;

        public BlockClipboardEntry(IBlock block)
            : this(block, false)
        {
        }

        public BlockClipboardEntry(IBlock block, bool isCut)
        {
            _blockName = block.BlockName;
            BlockID = block.ItemId;

            CacheProperties(
                new SerializedObject(block as Block),
                _blockPropertySnapshots,
                SerializedPropertyType.ObjectReference,
                SerializedPropertyType.Generic,
                SerializedPropertyType.ArraySize);

            IReadOnlyList<ICommand> sourceCommands = block.CommandList;
            for (int i = 0; i < sourceCommands.Count; i++)
            {
                ICommand commandEl = sourceCommands[i];
                if (commandEl == null)
                {
                    continue;
                }

                PrepareCommandForSnapshot(commandEl as Command, isCut);
                _commands.Add(new ClipboardObject(commandEl as Command));
            }
            if (block.EventHandler is UnityObj legacyHandler && legacyHandler != null)
            {
                _eventHandler = new ClipboardObject(legacyHandler);
            }
            else if (block.EventHandler is Hyphandler hyphandler)
            {
                // Snapshotted by value, so later edits to the source don't leak into the paste
                _hyphandlerSnapshot = HyphandlerCopier.DeepCopy(hyphandler);
            }
        }

        protected Hyphandler _hyphandlerSnapshot;

        public virtual int BlockID { get; protected set; }

        internal IBlock PasteBlock(IFlowchartHostCore flowWind, Flowchart flowchart)
        {
            var newBlock = flowWind.CreateBlock(flowchart, Vector2.zero);

            for (int i = 0; i < _commands.Count; i++)
            {
                ClipboardObject commandEl = _commands[i];
                var newCommand = flowchart.AddCommand(commandEl.type, newBlock as Block);
                ApplyJson(commandEl, newCommand as UnityObj);
            }

            // Copy event handler
            if (_eventHandler != null)
            {
                var newEventHandler = Undo.AddComponent(flowchart.gameObject, _eventHandler.type) as EventHandler;
                ApplyJson(_eventHandler, newEventHandler);

                newEventHandler.ParentBlock = newBlock;
                newBlock.EventHandler = newEventHandler;
            }
            else if (_hyphandlerSnapshot != null)
            {
                // Copied again so that repeated pastes don't share an instance
                newBlock.EventHandler = HyphandlerCopier.DeepCopy(_hyphandlerSnapshot);
            }

            // Copy block properties, but do not copy references because those were just assigned
            ApplyProperties(_blockPropertySnapshots, newBlock as Block);

            string suggestedNewName = _blockName + " (Copy)";
            newBlock.BlockName = UniqueKeyGenerator.GetUniqueKeyFor(suggestedNewName, flowchart.Blocks, newBlock);

            return newBlock;
        }

        /// <summary>
        /// Deep copies Hyphandlers through Unity's own cloning. JSON won't do:
        /// EditorJsonUtility drops object references nested in [SerializeReference] data.
        /// </summary>
        internal class HyphandlerCopier : ScriptableObject
        {
            [SerializeReference] protected Hyphandler _hyphandler;

            internal static Hyphandler DeepCopy(Hyphandler toCopy)
            {
                var holder = CreateInstance<HyphandlerCopier>();
                holder._hyphandler = toCopy;
                HyphandlerCopier clonedHolder = Instantiate(holder);
                Hyphandler result = clonedHolder._hyphandler;
                DestroyImmediate(holder);
                DestroyImmediate(clonedHolder);
                return result;
            }
        }

        internal void RestoreObjectReferences(IBlock pastedBlock, Flowchart flowchart,
            IDictionary<ushort, IBlock> pastedBlockLookup)
        {
            if (pastedBlock == null || flowchart == null)
            {
                return;
            }

            int commandCount = Mathf.Min(_commands.Count, pastedBlock.CommandList.Count);
            for (int i = 0; i < commandCount; i++)
            {
                ApplyObjectReferences(_commands[i], pastedBlock.CommandList[i] as UnityObj, 
                    flowchart, pastedBlockLookup);
            }

            if (_eventHandler != null && pastedBlock.EventHandler != null)
            {
                ApplyObjectReferences(_eventHandler, pastedBlock.EventHandler as UnityObj, 
                    flowchart, pastedBlockLookup);
            }
        }

        internal void RefreshPastedObjects(IBlock pastedBlock)
        {
            if (pastedBlock == null)
            {
                return;
            }

            for (int i = 0; i < pastedBlock.CommandList.Count; i++)
            {
                RefreshCommand(pastedBlock.CommandList[i] as Command);
            }

            RefreshCommand(pastedBlock.EventHandler as UnityObj);
        }

        private static void PrepareCommandForSnapshot(ICommand command, bool isCut)
        {
            if (command == null)
            {
                return;
            }

            if (isCut && command is IOnPreCutHandler preCutHandler)
            {
                preCutHandler.OnPreCut();
            }

            else if (command is IRefreshable refreshable)
            {
                refreshable.Refresh();
            }
        }

        private static void RefreshCommand(UnityObj commandOrHandler)
        {
            if (commandOrHandler is IRefreshable refreshable)
            {
                refreshable.Refresh();
            }
        }

        /// <remarks>
        /// The JSON lacks the object references nested in [SerializeReference] data, so
        /// <see cref="RestoreObjectReferences"/> has to run afterwards.
        /// </remarks>
        private static void ApplyJson(ClipboardObject source, UnityObj dest)
        {
            if (source == null || dest == null || string.IsNullOrEmpty(source.json))
            {
                return;
            }

            EditorJsonUtility.FromJsonOverwrite(source.json, dest);
        }

        private static void ApplyObjectReferences(ClipboardObject source, UnityObj dest, Flowchart flowchart, 
            IDictionary<ushort, IBlock> pastedBlockLookup)
        {
            if (source == null || dest == null || source.objectReferences == null)
            {
                return;
            }

            var destSO = new SerializedObject(dest);
            destSO.Update();

            for (int i = 0; i < source.objectReferences.Count; i++)
            {
                var snapshot = source.objectReferences[i];
                var destProp = destSO.FindProperty(snapshot.PropertyPath);
                bool propDoesNotApply = destProp == null || 
                    destProp.propertyType != SerializedPropertyType.ObjectReference;
                if (propDoesNotApply)
                {
                    continue;
                }

                if (snapshot.Other != null)
                {
                    // Only fills in what the JSON lost
                    if (destProp.objectReferenceValue == null)
                    {
                        destProp.objectReferenceValue = snapshot.Other;
                    }
                }
                else if (snapshot.IsBlock)
                {
                    IBlock resolved = null;

                    if (pastedBlockLookup != null && pastedBlockLookup.TryGetValue(snapshot.BlockId, out var pasted))
                    {
                        resolved = pasted;
                    }
                    else if (flowchart != null)
                    {
                        resolved = flowchart.GetBlock(snapshot.BlockId);
                        if (resolved == null)
                        {
                            resolved = flowchart.GetBlock(snapshot.BlockName);
                        }
                        
                    }

                    destProp.objectReferenceValue = resolved as UnityObj;
                }
                else
                {
                    var resolvedFlowchart = ResolveFlowchart(snapshot, flowchart);
                    destProp.objectReferenceValue = resolvedFlowchart;
                }
            }

            destSO.ApplyModifiedProperties();
        }

        private static Flowchart ResolveFlowchart(ClipboardObject.ObjectReferenceSnapshot snapshot, Flowchart current)
        {
            if (snapshot == null)
            {
                return current;
            }

            if (current != null && current.UniqueId == snapshot.FlowchartId)
            {
                return current;
            }

            var flowcharts = UnityObj.FindObjectsByType<Flowchart>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < flowcharts.Length; i++)
            {
                var fc = flowcharts[i];
                if (fc != null && fc.UniqueId == snapshot.FlowchartId)
                {
                    return fc;
                }
            }

            for (int i = 0; i < flowcharts.Length; i++)
            {
                var fc = flowcharts[i];
                if (fc != null && fc.name == snapshot.FlowchartName)
                {
                    return fc;
                }
            }

            return current;
        }

        private static void CacheProperties(SerializedObject source, IList<SerializedPropertySnapshot> dest, 
            params SerializedPropertyType[] excludeTypes)
        {
            if (source == null || dest == null)
            {
                return;
            }

            var prop = source.GetIterator();

            while (prop.NextVisible(true))
            {
                if (excludeTypes.Contains(prop.propertyType))
                    continue;

                if (prop.propertyType == SerializedPropertyType.ManagedReference ||
                    prop.propertyType == SerializedPropertyType.ExposedReference)
                {
                    continue;
                }

                dest.Add(new SerializedPropertySnapshot(prop));
            }
        }

        private static void ApplyProperties(IList<SerializedPropertySnapshot> source, UnityObj dest)
        {
            if (source == null || dest == null)
            {
                return;
            }

            var destSO = new SerializedObject(dest);
            destSO.Update();

            for (int i = 0; i < source.Count; i++)
            {
                var snapshot = source[i];
                var destProp = destSO.FindProperty(snapshot.PropertyPath);
                if (destProp == null || destProp.propertyType != snapshot.PropertyType)
                {
                    continue;
                }

                snapshot.ApplyTo(destProp);
            }

            destSO.ApplyModifiedProperties();
        }

        private sealed class SerializedPropertySnapshot
        {
            public SerializedPropertySnapshot(SerializedProperty prop)
            {
                PropertyPath = prop.propertyPath;
                PropertyType = prop.propertyType;

                switch (PropertyType)
                {
                    case SerializedPropertyType.Integer:
                    case SerializedPropertyType.LayerMask:
                    case SerializedPropertyType.Character:
                        IntValue = prop.intValue;
                        break;

                    case SerializedPropertyType.Boolean:
                        BoolValue = prop.boolValue;
                        break;

                    case SerializedPropertyType.Float:
                        FloatValue = prop.floatValue;
                        break;

                    case SerializedPropertyType.String:
                        StringValue = prop.stringValue;
                        break;

                    case SerializedPropertyType.Color:
                        ColorValue = prop.colorValue;
                        break;

                    case SerializedPropertyType.Enum:
                        EnumValueIndex = prop.enumValueIndex;
                        break;

                    case SerializedPropertyType.Vector2:
                        Vector2Value = prop.vector2Value;
                        break;

                    case SerializedPropertyType.Vector3:
                        Vector3Value = prop.vector3Value;
                        break;

                    case SerializedPropertyType.Vector4:
                        Vector4Value = prop.vector4Value;
                        break;

                    case SerializedPropertyType.Rect:
                        RectValue = prop.rectValue;
                        break;

                    case SerializedPropertyType.Bounds:
                        BoundsValue = prop.boundsValue;
                        break;

                    case SerializedPropertyType.Quaternion:
                        QuaternionValue = prop.quaternionValue;
                        break;

                    case SerializedPropertyType.Vector2Int:
                        Vector2IntValue = prop.vector2IntValue;
                        break;

                    case SerializedPropertyType.Vector3Int:
                        Vector3IntValue = prop.vector3IntValue;
                        break;

                    case SerializedPropertyType.RectInt:
                        RectIntValue = prop.rectIntValue;
                        break;

                    case SerializedPropertyType.BoundsInt:
                        BoundsIntValue = prop.boundsIntValue;
                        break;

                    case SerializedPropertyType.AnimationCurve:
                        AnimationCurveValue = prop.animationCurveValue;
                        break;

                    case SerializedPropertyType.Gradient:
                        GradientValue = prop.gradientValue;
                        break;

                    case SerializedPropertyType.Hash128:
                        Hash128Value = prop.hash128Value;
                        break;
                }
            }

            public string PropertyPath { get; }
            public SerializedPropertyType PropertyType { get; }

            public int IntValue { get; }
            public bool BoolValue { get; }
            public float FloatValue { get; }
            public string StringValue { get; }
            public Color ColorValue { get; }
            public int EnumValueIndex { get; }
            public Vector2 Vector2Value { get; }
            public Vector3 Vector3Value { get; }
            public Vector4 Vector4Value { get; }
            public Rect RectValue { get; }
            public Bounds BoundsValue { get; }
            public Quaternion QuaternionValue { get; }
            public Vector2Int Vector2IntValue { get; }
            public Vector3Int Vector3IntValue { get; }
            public RectInt RectIntValue { get; }
            public BoundsInt BoundsIntValue { get; }
            public AnimationCurve AnimationCurveValue { get; }
            public Gradient GradientValue { get; }
            public Hash128 Hash128Value { get; }

            public void ApplyTo(SerializedProperty dest)
            {
                switch (PropertyType)
                {
                    case SerializedPropertyType.Integer:
                    case SerializedPropertyType.LayerMask:
                    case SerializedPropertyType.Character:
                        dest.intValue = IntValue;
                        break;

                    case SerializedPropertyType.Boolean:
                        dest.boolValue = BoolValue;
                        break;

                    case SerializedPropertyType.Float:
                        dest.floatValue = FloatValue;
                        break;

                    case SerializedPropertyType.String:
                        dest.stringValue = StringValue;
                        break;

                    case SerializedPropertyType.Color:
                        dest.colorValue = ColorValue;
                        break;

                    case SerializedPropertyType.Enum:
                        dest.enumValueIndex = EnumValueIndex;
                        break;

                    case SerializedPropertyType.Vector2:
                        dest.vector2Value = Vector2Value;
                        break;

                    case SerializedPropertyType.Vector3:
                        dest.vector3Value = Vector3Value;
                        break;

                    case SerializedPropertyType.Vector4:
                        dest.vector4Value = Vector4Value;
                        break;

                    case SerializedPropertyType.Rect:
                        dest.rectValue = RectValue;
                        break;

                    case SerializedPropertyType.Bounds:
                        dest.boundsValue = BoundsValue;
                        break;

                    case SerializedPropertyType.Quaternion:
                        dest.quaternionValue = QuaternionValue;
                        break;

                    case SerializedPropertyType.Vector2Int:
                        dest.vector2IntValue = Vector2IntValue;
                        break;

                    case SerializedPropertyType.Vector3Int:
                        dest.vector3IntValue = Vector3IntValue;
                        break;

                    case SerializedPropertyType.RectInt:
                        dest.rectIntValue = RectIntValue;
                        break;

                    case SerializedPropertyType.BoundsInt:
                        dest.boundsIntValue = BoundsIntValue;
                        break;

                    case SerializedPropertyType.AnimationCurve:
                        dest.animationCurveValue = AnimationCurveValue;
                        break;

                    case SerializedPropertyType.Gradient:
                        dest.gradientValue = GradientValue;
                        break;

                    case SerializedPropertyType.Hash128:
                        dest.hash128Value = Hash128Value;
                        break;
                }
            }
        }
    }
}
