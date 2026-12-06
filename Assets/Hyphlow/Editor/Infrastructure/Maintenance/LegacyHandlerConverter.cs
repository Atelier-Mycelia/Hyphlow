using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// Replaces the legacy (MonoBehaviour) event handlers on Blocks with their Hyphandler
    /// successors, carrying over their saved settings. Shared by the Hyphration Control Panel
    /// entry and anything else that migrates Flowcharts.
    ///
    /// Only handlers whose successor is listed in <see cref="Conversions"/> get converted. A
    /// user's own subclass of a legacy handler is never touched, since it may rely on things
    /// the successor doesn't have.
    /// </summary>
    public static class LegacyHandlerConverter
    {
        private const string HyphandlerField = "_hyphandler";
        private const string LegacyHandlerField = "_legacyEventHandler";
        /// <summary>
        /// What <see cref="LegacyVariableConverter.Migration.Kind"/> says for these conversions.
        /// </summary>
        public const string MigrationKind = "Event handler on Block";

        private const string SuppressField = "_suppressBlockAutoSelect";

        /// <summary>
        /// One legacy handler type, its successor, and which saved fields move where. Paths
        /// are legacy field name to Hyphandler field name.
        /// </summary>
        private sealed class Conversion
        {
            public Type Hyphandler;
            public (string from, string to)[] Fields = Array.Empty<(string, string)>();

            /// <summary>
            /// For what can't be copied as it is. It gets the legacy handler, the new
            /// handler's property and a way to apply what's been set so far (needed before
            /// reaching into a managed reference that was just created).
            /// </summary>
            public Action<SerializedObject, SerializedProperty, Action> Adjust;
        }

        // Values the successors' enums share with the legacy ones, so they're copied as is
        private static readonly Dictionary<Type, Conversion> Conversions =
            new Dictionary<Type, Conversion>
            {
                [typeof(Legacy.GameStarted)] = new Conversion
                {
                    Hyphandler = typeof(GameStarted),
                    Fields = new[] { ("_waitForFrames", "_waitForFrames") }
                },
                [typeof(Legacy.KeyPressed)] = new Conversion
                {
                    Hyphandler = typeof(KeyPressed),
                    Fields = new[] { ("keyPressType", "_keyPressType"), ("keyCode", "_keyCode") }
                },
                [typeof(Legacy.UpdateTick)] = new Conversion
                {
                    Hyphandler = typeof(UpdateTick),
                    Fields = new[] { ("_fireOn", "_fireOn") }
                },
                [typeof(Legacy.ApplicationState)] = new Conversion
                {
                    Hyphandler = typeof(ApplicationState),
                    Fields = new[] { ("FireOn", "_fireOn") }
                },
                [typeof(Legacy.FlowchartEnabled)] = new Conversion
                {
                    Hyphandler = typeof(FlowchartEnabled)
                },
                [typeof(Legacy.Mouse)] = new Conversion
                {
                    Hyphandler = typeof(Mouse),
                    Fields = new[] { ("FireOn", "_fireOn") }
                },
                [typeof(Legacy.TransformChanged)] = new Conversion
                {
                    Hyphandler = typeof(TransformChanged),
                    Fields = new[] { ("FireOn", "_fireOn") }
                },
                [typeof(Legacy.AnimatorState)] = new Conversion
                {
                    Hyphandler = typeof(AnimatorState),
                    Fields = new[] { ("FireOn", "_fireOn"), ("IKLayer", "_ikLayer") }
                },
                [typeof(Legacy.Render)] = new Conversion
                {
                    Hyphandler = typeof(Render),
                    Fields = new[] { ("FireOn", "_fireOn") },
                    Adjust = DropUnsupportedRenderMessages
                },
                [typeof(Legacy.MessageReceived)] = new Conversion
                {
                    Hyphandler = typeof(MessageReceived),
                    Fields = new[] { ("_message", "_message") }
                },
                [typeof(Legacy.Collision)] = new Conversion
                {
                    Hyphandler = typeof(Collision),
                    Fields = new[]
                    {
                        ("FireOn", "_fireOn"),
                        ("_tagFilter", "_tagFilter"),
                        ("_collisionVar", "_output")
                    },
                    Adjust = ConvertWatchTarget
                },
                [typeof(Legacy.Trigger)] = new Conversion
                {
                    Hyphandler = typeof(Trigger),
                    Fields = new[]
                    {
                        ("FireOn", "_fireOn"),
                        ("_tagFilter", "_tagFilter"),
                        ("_colliderVar", "_output")
                    },
                    Adjust = ConvertWatchTarget
                },
            };

        // The legacy handlers keep their target as a GameObjectData, and the successors as an
        // AnyVariableData that holds one of those, so the data moves into it unchanged. Either
        // way, leaving the target empty means the Flowchart's own object.
        private static void ConvertWatchTarget(SerializedObject legacy,
            SerializedProperty hyphandler, Action flush)
        {
            SerializedProperty from = legacy.FindProperty("_toWatch");
            SerializedProperty to = hyphandler.FindPropertyRelative("_toWatch");
            if (from == null || to == null)
            {
                Debug.LogWarning("Couldn't carry over the watched object of " +
                    $"{legacy.targetObject.GetType().Name}: field not found.",
                    legacy.targetObject);
                return;
            }

            if (IsDefaultWatchTarget(legacy, from))
            {
                return;
            }

            to.FindPropertyRelative("_data").managedReferenceValue = new GameObjectData();
            flush();

            var problems = new List<string>();
            bool copied = SerializedPropertyCopier.Copy(from, to.FindPropertyRelative("_data"),
                problems);
            copied &= SerializedPropertyCopier.Copy(from.FindPropertyRelative("_backingVarRef"),
                to.FindPropertyRelative("_backingVarRef"), problems);
            if (!copied)
            {
                Debug.LogWarning("Couldn't fully carry over the watched object of " +
                    $"{legacy.targetObject.GetType().Name}:\n  - " +
                    string.Join("\n  - ", problems), legacy.targetObject);
            }
        }

        // The successor has no OnPreCull, OnPreRender or OnPostRender (Built-in pipeline only),
        // so those bits would only linger in the data
        private static void DropUnsupportedRenderMessages(SerializedObject legacy,
            SerializedProperty hyphandler, Action flush)
        {
            const int supported = (int)(Render.RenderMessageFlags.OnRenderObject |
                Render.RenderMessageFlags.OnWillRenderObject |
                Render.RenderMessageFlags.OnBecameInvisible |
                Render.RenderMessageFlags.OnBecameVisible);

            SerializedProperty fireOn = hyphandler.FindPropertyRelative("_fireOn");
            fireOn.intValue &= supported;
        }

        // The legacy handlers put their own object in an empty target when they subscribe, which
        // is no different from the successors' default of the Flowchart's object
        private static bool IsDefaultWatchTarget(SerializedObject legacy, SerializedProperty target)
        {
            bool hasVariable = target.FindPropertyRelative("_backingVarRef._owningSource")
                .objectReferenceValue != null ||
                target.FindPropertyRelative("gameObjectRef").objectReferenceValue != null;
            if (hasVariable)
            {
                return false;
            }

            UnityObj value = target.FindPropertyRelative("_value").objectReferenceValue;
            return value == null ||
                (legacy.targetObject is Component host && value == host.gameObject);
        }

        /// <summary>
        /// Whether the handler is one that <see cref="MigrateFlowchart"/> knows how to convert.
        /// </summary>
        public static bool CanConvert(IEventHandler handler)
        {
            return handler is EventHandler legacy && Conversions.ContainsKey(legacy.GetType());
        }

        /// <summary>
        /// How many Blocks <see cref="MigrateFlowchart"/> would convert.
        /// </summary>
        public static int CountMigratable(Flowchart flowchart)
        {
            return flowchart == null ?
                0 :
                CollectMigratable(flowchart, warn: false).Count;
        }

        /// <summary>
        /// Gives each Block of the Flowchart that has a convertible legacy handler its
        /// Hyphandler successor, and destroys the legacy component. Blocks that are part of a
        /// prefab instance are left alone, since a scene can't remove components that belong to
        /// the prefab; the prefab itself is where those get migrated. Returns how many Blocks
        /// were converted, and describes each one in <paramref name="migrations"/> if it's
        /// given. Run it after the variables have been migrated, as handlers may refer to them.
        /// </summary>
        public static int MigrateFlowchart(Flowchart flowchart, bool recordUndo,
            List<LegacyVariableConverter.Migration> migrations = null)
        {
            if (flowchart == null)
            {
                return 0;
            }

            List<Block> blocks = CollectMigratable(flowchart, warn: true);
            for (int i = 0; i < blocks.Count; i++)
            {
                Block block = blocks[i];
                var legacy = (EventHandler)block.EventHandler;
                Conversion conversion = Conversions[legacy.GetType()];
                string fromType = legacy.GetType().Name;

                Convert(block, legacy, conversion, recordUndo);
                migrations?.Add(new LegacyVariableConverter.Migration
                {
                    Key = block.BlockName,
                    Kind = MigrationKind,
                    FromType = fromType,
                    ToType = conversion.Hyphandler.Name,
                    Source = flowchart.name
                });
            }

            return blocks.Count;
        }

        private static void Convert(Block block, EventHandler legacy, Conversion conversion,
            bool recordUndo)
        {
            if (recordUndo)
            {
                Undo.SetCurrentGroupName("Migrate event handler");
            }

            var blockObject = new SerializedObject(block);
            var legacyObject = new SerializedObject(legacy);

            blockObject.FindProperty(HyphandlerField).managedReferenceValue =
                Activator.CreateInstance(conversion.Hyphandler);
            blockObject.FindProperty(LegacyHandlerField).objectReferenceValue = null;
            Apply(blockObject, recordUndo);

            // The managed reference has to exist in the data before its fields can be reached
            blockObject.Update();
            SerializedProperty hyphandler = blockObject.FindProperty(HyphandlerField);
            CopyField(legacyObject, SuppressField, hyphandler, SuppressField);
            for (int i = 0; i < conversion.Fields.Length; i++)
            {
                CopyField(legacyObject, conversion.Fields[i].from, hyphandler,
                    conversion.Fields[i].to);
            }

            conversion.Adjust?.Invoke(legacyObject, hyphandler, () =>
            {
                Apply(blockObject, recordUndo);
                blockObject.Update();
            });
            Apply(blockObject, recordUndo);

            if (recordUndo)
            {
                Undo.DestroyObjectImmediate(legacy);
            }
            else
            {
                UnityObj.DestroyImmediate(legacy);
            }

            EditorUtility.SetDirty(block);
        }

        private static void Apply(SerializedObject serializedObject, bool recordUndo)
        {
            if (recordUndo)
            {
                serializedObject.ApplyModifiedProperties();
            }
            else
            {
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CopyField(SerializedObject from, string fromName,
            SerializedProperty hyphandler, string toName)
        {
            SerializedProperty source = from.FindProperty(fromName);
            SerializedProperty destination = hyphandler.FindPropertyRelative(toName);
            if (source == null || destination == null)
            {
                Debug.LogWarning($"Couldn't carry over '{fromName}' from " +
                    $"{from.targetObject.GetType().Name}: field not found.", from.targetObject);
                return;
            }

            var problems = new List<string>();
            if (!SerializedPropertyCopier.Copy(source, destination, problems))
            {
                Debug.LogWarning($"Couldn't fully carry over '{fromName}' from " +
                    $"{from.targetObject.GetType().Name}:\n  - " +
                    string.Join("\n  - ", problems), from.targetObject);
            }
        }

        private static List<Block> CollectMigratable(Flowchart flowchart, bool warn)
        {
            var results = new List<Block>();
            Block[] found = flowchart.GetComponentsInChildren<Block>(true);
            for (int i = 0; i < found.Length; i++)
            {
                Block candidate = found[i];
                if (candidate == null || !ReferenceEquals(candidate.ParentFlowchart, flowchart) ||
                    !CanConvert(candidate.EventHandler))
                {
                    continue;
                }

                if (PrefabUtility.IsPartOfPrefabInstance(candidate))
                {
                    if (warn)
                    {
                        Debug.LogWarning($"Skipped the event handler of Block " +
                            $"'{candidate.BlockName}' on '{flowchart.name}': it belongs to a " +
                            "prefab instance, so it has to be migrated in the prefab itself.",
                            candidate);
                    }
                    continue;
                }

                results.Add(candidate);
            }

            return results;
        }
    }
}
