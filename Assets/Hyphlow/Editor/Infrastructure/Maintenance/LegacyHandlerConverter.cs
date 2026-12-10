using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;
using LegacyEventHandler = AtMycelia.Hyphlow.EventHandler;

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
        private const string ActiveField = "_isActive";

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
                    Fields = new[] { ("_message", "_message") },
                    Adjust = CarryOldMessage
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
                    Adjust = Chain(ConvertWatchTarget, CarryOldTags,
                        VariableComponent("collisionVar", "_output"))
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
                    Adjust = Chain(ConvertWatchTarget, CarryOldTags,
                        VariableComponent("colliderVar", "_output"))
                },
                [typeof(Legacy.Particle)] = new Conversion
                {
                    Hyphandler = typeof(Particle),
                    Fields = new[] { ("FireOn", "_fireOn") },
                    Adjust = Chain(CarryOldTags,
                        VariableComponent("GOcolliderVar", "_output"))
                },
                [typeof(Legacy.InputActionEventHandler)] = new Conversion
                {
                    Hyphandler = typeof(InputActionEventHandler),
                    Fields = new[] { ("inputAction", "_inputAction") },
                    Adjust = VariableComponent("variable", "_output")
                },
                [typeof(Legacy.EndEdit)] = new Conversion
                {
                    Hyphandler = typeof(EndEdit),
                    Adjust = ComponentTarget("targetInputField")
                },
                [typeof(Legacy.SliderChanged)] = new Conversion
                {
                    Hyphandler = typeof(SliderChanged),
                    Adjust = Chain(ComponentTarget("targetSlider"),
                        VariableComponent("outFloatVariable", "_output"))
                },
                [typeof(Legacy.ToggleChanged)] = new Conversion
                {
                    Hyphandler = typeof(ToggleChanged),
                    Adjust = Chain(ComponentTarget("targetToggle"),
                        VariableComponent("toggleState", "_output"))
                },
                [typeof(Legacy.InputFieldTextChanged)] = new Conversion
                {
                    Hyphandler = typeof(InputFieldTextChanged),
                    Adjust = Chain(GameObjectVariableTarget("inputFieldHolder"),
                        VariableComponent("output", "_output"))
                },
                [typeof(Legacy.ButtonClicked)] = new Conversion
                {
                    Hyphandler = typeof(ButtonClicked),
                    Adjust = ConvertButtonTarget
                },
                [typeof(Legacy.ButtonInGroupClicked)] = new Conversion
                {
                    Hyphandler = typeof(ButtonClicked),
                    Adjust = ConvertButtonGroup
                },
            };

        private static Action<SerializedObject, SerializedProperty, Action> Chain(
            params Action<SerializedObject, SerializedProperty, Action>[] adjustments)
        {
            return (legacy, hyphandler, flush) =>
            {
                for (int i = 0; i < adjustments.Length; i++)
                {
                    adjustments[i](legacy, hyphandler, flush);
                }
            };
        }

        // A legacy Variable component can't be referenced from a Hyphandler's VariableReference
        // as an object. The reference holds the variable's id and its Flowchart instead, and
        // the id survives the variable's own migration (see LegacyVariableConverter), which
        // is why handlers have to be converted first.
        private static Action<SerializedObject, SerializedProperty, Action> VariableComponent(
            string legacyField, string newField)
        {
            return (legacy, hyphandler, flush) =>
            {
                SerializedProperty from = legacy.FindProperty(legacyField);
                SerializedProperty to = hyphandler.FindPropertyRelative(newField);
                if (from == null || to == null)
                {
                    Debug.LogWarning($"Couldn't carry over '{legacyField}' from " +
                        $"{legacy.targetObject.GetType().Name}: field not found.",
                        legacy.targetObject);
                    return;
                }

                WriteReference(from.objectReferenceValue as Variable, to, legacy.targetObject);
            };
        }

        private static void WriteReference(Variable variable, SerializedProperty reference,
            UnityObj context)
        {
            if (variable == null)
            {
                return;
            }

            Flowchart owner = variable.GetComponentInParent<Flowchart>();
            if (variable.ItemId == Variable.InvalidID || owner == null)
            {
                Debug.LogWarning($"Couldn't carry over the reference to variable " +
                    $"'{variable.Key}': it has no id or Flowchart yet.", context);
                return;
            }

            reference.FindPropertyRelative("_itemId").intValue = variable.ItemId;
            reference.FindPropertyRelative("_owningSource").objectReferenceValue = owner;
        }

        // Tags used to be plain strings. The legacy handlers convert them in a delayed call after
        // loading (Particle never saves the result), so they're read from the old field here
        private static void CarryOldTags(SerializedObject legacy,
            SerializedProperty hyphandler, Action flush)
        {
            SerializedProperty old = legacy.FindProperty("tagFilter");
            if (old == null || old.arraySize == 0)
            {
                return;
            }

            SerializedProperty tags = hyphandler.FindPropertyRelative("_tagFilter._tagFilter");
            tags.arraySize = old.arraySize;
            for (int i = 0; i < old.arraySize; i++)
            {
                SetLiteral(tags.GetArrayElementAtIndex(i),
                    old.GetArrayElementAtIndex(i).stringValue);
            }
        }

        // The message used to be a plain string, and nothing moves it for event handlers
        private static void CarryOldMessage(SerializedObject legacy,
            SerializedProperty hyphandler, Action flush)
        {
            string old = legacy.FindProperty("_oldMessage")?.stringValue;
            if (!string.IsNullOrEmpty(old))
            {
                SetLiteral(hyphandler.FindPropertyRelative("_message"), old);
            }
        }

        private static void SetLiteral(SerializedProperty stringData, string value)
        {
            stringData.FindPropertyRelative("_value").stringValue = value;
            // A leftover pre-migration literal would overwrite the value later
            stringData.FindPropertyRelative("stringVal").stringValue = string.Empty;
        }

        // A control the legacy handler pointed at directly becomes a Component target
        private static Action<SerializedObject, SerializedProperty, Action> ComponentTarget(
            string legacyField)
        {
            return (legacy, hyphandler, flush) =>
            {
                UnityObj control = legacy.FindProperty(legacyField)?.objectReferenceValue;
                if (control == null)
                {
                    return;
                }

                SerializedProperty target = hyphandler.FindPropertyRelative("_target");
                target.FindPropertyRelative("_data").managedReferenceValue = new ComponentData();
                flush();
                target.FindPropertyRelative("_data._value").objectReferenceValue = control;
            };
        }

        // The legacy handler held the input field's GameObject in a GameObjectVariable
        private static Action<SerializedObject, SerializedProperty, Action> GameObjectVariableTarget(
            string legacyField)
        {
            return (legacy, hyphandler, flush) =>
            {
                var holder = legacy.FindProperty(legacyField)?.objectReferenceValue as Variable;
                if (holder == null)
                {
                    return;
                }

                SerializedProperty target = hyphandler.FindPropertyRelative("_target");
                target.FindPropertyRelative("_data").managedReferenceValue = new GameObjectData();
                flush();
                WriteReference(holder, target.FindPropertyRelative("_data._backingVarRef"),
                    legacy.targetObject);
                WriteReference(holder, target.FindPropertyRelative("_backingVarRef"),
                    legacy.targetObject);
            };
        }

        private static void ConvertButtonTarget(SerializedObject legacy,
            SerializedProperty hyphandler, Action flush)
        {
            SerializedProperty targets = hyphandler.FindPropertyRelative("_targets");
            SerializedProperty from = legacy.FindProperty("_targetButton");
            object data = from?.FindPropertyRelative("_data").managedReferenceValue;
            var oldButton = legacy.FindProperty("_oldTargetButton")?.objectReferenceValue
                as UnityEngine.UI.Button;

            if (data == null && oldButton == null)
            {
                return;
            }

            targets.arraySize = 1;
            flush();
            SerializedProperty to = hyphandler.FindPropertyRelative("_targets")
                .GetArrayElementAtIndex(0);
            if (data == null)
            {
                // What the legacy handler's own backwards compatibility would have made of it
                SetGameObjectTarget(to, oldButton.gameObject, flush);
                return;
            }

            to.FindPropertyRelative("_data").managedReferenceValue =
                Activator.CreateInstance(data.GetType());
            flush();
            to = hyphandler.FindPropertyRelative("_targets").GetArrayElementAtIndex(0);
            CopyAnyData(from, to, legacy.targetObject);
        }

        private static void ConvertButtonGroup(SerializedObject legacy,
            SerializedProperty hyphandler, Action flush)
        {
            SerializedProperty parents = legacy.FindProperty("parents");
            if (parents == null || parents.arraySize == 0)
            {
                return;
            }

            // The legacy handler responded to every button under each parent
            hyphandler.FindPropertyRelative("_includeChildren").boolValue = true;

            var objects = new List<UnityObj>();
            for (int i = 0; i < parents.arraySize; i++)
            {
                objects.Add(parents.GetArrayElementAtIndex(i).objectReferenceValue);
            }

            hyphandler.FindPropertyRelative("_targets").arraySize = objects.Count;
            flush();
            for (int i = 0; i < objects.Count; i++)
            {
                SerializedProperty to = hyphandler.FindPropertyRelative("_targets")
                    .GetArrayElementAtIndex(i);
                SetGameObjectTarget(to, objects[i] as GameObject, flush);
            }
        }

        private static void SetGameObjectTarget(SerializedProperty target, GameObject value,
            Action flush)
        {
            string path = target.propertyPath;
            SerializedObject owner = target.serializedObject;
            target.FindPropertyRelative("_data").managedReferenceValue = new GameObjectData();
            flush();
            owner.FindProperty(path + "._data._value").objectReferenceValue = value;
        }

        // Copies an AnyVariableData whose held data has already been created to match
        private static void CopyAnyData(SerializedProperty from, SerializedProperty to,
            UnityObj context)
        {
            SerializedProperty fromData = from.FindPropertyRelative("_data");
            SerializedProperty toData = to.FindPropertyRelative("_data");
            var problems = new List<string>();
            bool copied = SerializedPropertyCopier.Copy(fromData, toData, problems);
            copied &= SerializedPropertyCopier.Copy(from.FindPropertyRelative("_backingVarRef"),
                to.FindPropertyRelative("_backingVarRef"), problems);
            CarryUnmigratedFields(fromData, toData, to);
            if (!copied)
            {
                Debug.LogWarning("Couldn't fully carry over a target:\n  - " +
                    string.Join("\n  - ", problems), context);
            }
        }

        // VariableData moves its pre-migration fields (a legacy Variable component, or a
        // literal in a field like gameObjectVal) into their new places in a delayed call after
        // loading, so right after loading a scene or prefab they may still be where they were
        private static void CarryUnmigratedFields(SerializedProperty fromData,
            SerializedProperty toData, SerializedProperty any)
        {
            SerializedProperty child = fromData.Copy();
            SerializedProperty end = fromData.GetEndProperty();
            int childDepth = fromData.depth + 1;
            bool hasMore = child.Next(true);
            while (hasMore && !SerializedProperty.EqualContents(child, end))
            {
                bool direct = child.depth == childDepth &&
                    child.propertyType == SerializedPropertyType.ObjectReference &&
                    child.objectReferenceValue != null;
                if (direct && child.objectReferenceValue is Variable variable)
                {
                    WriteReference(variable, toData.FindPropertyRelative("_backingVarRef"),
                        variable);
                    WriteReference(variable, any.FindPropertyRelative("_backingVarRef"), variable);
                }
                else if (direct && child.name.EndsWith("Val", StringComparison.Ordinal))
                {
                    SerializedProperty literal = toData.FindPropertyRelative("_value");
                    if (literal != null && literal.objectReferenceValue == null)
                    {
                        literal.objectReferenceValue = child.objectReferenceValue;
                    }
                }

                hasMore = child.Next(false);
            }
        }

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
            CarryUnmigratedFields(from, to.FindPropertyRelative("_data"), to);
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
            if (value == null)
            {
                value = target.FindPropertyRelative("gameObjectVal").objectReferenceValue;
            }

            return value == null ||
                (legacy.targetObject is Component host && host != null && value == host.gameObject);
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
        /// Hyphandler successor, and destroys the legacy component. Blocks whose handler is
        /// inherited from a prefab are left alone, since an instance or variant can't remove
        /// components that belong to the prefab; the prefab itself is where those get migrated. Returns how many Blocks
        /// were converted, and describes each one in <paramref name="migrations"/> if it's
        /// given. Run it before the variables are migrated, as handlers may refer to legacy Variable
        /// components, which that destroys.
        /// </summary>
        public static int MigrateFlowchart(Flowchart flowchart, bool recordUndo,
            List<LegacyVariableConverter.Migration> migrations = null)
        {
            if (flowchart == null)
            {
                return 0;
            }

            List<Block> blocks = CollectMigratable(flowchart, warn: true, migrations);
            for (int i = 0; i < blocks.Count; i++)
            {
                Block block = blocks[i];
                var legacy = (EventHandler)block.EventHandler;
                Conversion conversion = Conversions[legacy.GetType()];
                string fromType = legacy.GetType().Name;

                Convert(block, legacy, conversion, recordUndo);
                var newMigration = new LegacyVariableConverter.Migration
                {
                    Key = block.BlockName,
                    Kind = MigrationKind,
                    FromType = $"{fromType} (legacy)",
                    // ^Both usually share a short name, so say which is which
                    ToType = $"{conversion.Hyphandler.Name} (Hyphandler)",
                    Source = flowchart.name
                };
                migrations?.Add(newMigration);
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

            SerializedProperty modernProp = blockObject.FindProperty(HyphandlerField);
            object modernHandler = Activator.CreateInstance(conversion.Hyphandler);
            modernProp.managedReferenceValue = modernHandler;

            SerializedProperty legacyProp = blockObject.FindProperty(LegacyHandlerField);
            legacyProp.objectReferenceValue = null;
            Apply(blockObject, recordUndo);

            // The managed reference has to exist in the data before its fields can be reached
            blockObject.Update();
            CopyField(legacyObject, SuppressField, modernProp, SuppressField);
            modernProp.FindPropertyRelative(ActiveField).boolValue = legacy.enabled;
            for (int i = 0; i < conversion.Fields.Length; i++)
            {
                string from = conversion.Fields[i].from;
                string to = conversion.Fields[i].to;
                CopyField(legacyObject, from, modernProp, to);
            }

            conversion.Adjust?.Invoke(legacyObject, modernProp, ApplyThenUpdateBlock);
            void ApplyThenUpdateBlock()
            {
                Apply(blockObject, recordUndo);
                blockObject.Update();
            }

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
            string logMessage = null;
            UnityObj targObj = from.targetObject;
            string fromTargetType = from.targetObject.GetType().Name;
            if (source == null || destination == null)
            {
                logMessage = $"Couldn't carry over '{fromName}' from " +
                    $"{fromTargetType}: field not found.";
                Debug.LogWarning(logMessage, targObj);
                return;
            }

            var problems = new List<string>();
            if (!SerializedPropertyCopier.Copy(source, destination, problems))
            {
                string problemsToLog = string.Join("\n  - ", problems);
                logMessage = $"Couldn't fully carry over '{fromName}' from " +
                    $"{fromTargetType}:\n  - {problemsToLog}";
                Debug.LogWarning(logMessage, targObj);
            }
        }

        private static List<Block> CollectMigratable(Flowchart flowchart, bool warn,
            List<LegacyVariableConverter.Migration> migrations = null)
        {
            var results = new List<Block>();
            Block[] found = flowchart.GetComponentsInChildren<Block>(true);
            for (int i = 0; i < found.Length; i++)
            {
                Block candidate = found[i];
                
                if (!ValidToMigrate(candidate, flowchart))
                {
                    continue;
                }

                LegacyEventHandler legacy = (LegacyEventHandler)candidate.EventHandler;
                // A handler the instance (or variant) added itself can be replaced right
                // there. One inherited from the prefab can't be removed by an instance, so
                // that has to be migrated in the prefab it comes from.
                if (PrefabUtility.IsPartOfPrefabInstance(candidate) &&
                    !PrefabUtility.IsAddedComponentOverride(legacy))
                {
                    if (warn)
                    {
                        UnityObj source = PrefabUtility.GetCorrespondingObjectFromSource(candidate);
                        string where = source != null ?
                            $"'{AssetDatabase.GetAssetPath(source)}'" :
                            "the prefab it comes from";
                        string logMessage = $"Skipped the event handler of Block " +
                            $"'{candidate.BlockName}' on '{flowchart.name}': it's inherited, " +
                            $"so it has to be migrated in {where}.";
                        Debug.LogWarning(logMessage, candidate);
                        migrations?.Add(new LegacyVariableConverter.Migration
                        {
                            Key = candidate.BlockName,
                            Kind = MigrationKind,
                            FromType = $"{legacy.GetType().Name} (legacy)",
                            Source = flowchart.name,
                            SkipReason = $"Inherited, so it has to be migrated in {where}"
                        });
                    }
                    continue;
                }

                results.Add(candidate);
            }

            return results;
        }
    
        private static bool ValidToMigrate(Block block, Flowchart flowchart)
        {   
            if (block == null || flowchart == null || 
            !(block.EventHandler is LegacyEventHandler legacyHandler))
            {
                return false;
            }

            bool blockIsOnFc = ReferenceEquals(block.ParentFlowchart, flowchart);
            bool handlerIsConvertible = CanConvert(legacyHandler);

            bool result = blockIsOnFc && handlerIsConvertible;
            return result;
        }
    }
}
