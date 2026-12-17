using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace AtMycelia.Hyphlow.EditorExt
{
    /// <summary>
    /// Replaces the legacy (MonoBehaviour) Commands in Blocks with their Hyphommand successors,
    /// carrying over their saved settings, their place in the Block, indent and enabled state.
    ///
    /// Only Commands whose successor is listed in <see cref="Conversions"/> get converted. A
    /// user's own subclass of a legacy Command is never touched, since it may rely on things
    /// the successor doesn't have.
    ///
    /// The Commands that structure a Block's flow (If, Else If, Else, End, While, Loop Range,
    /// Break) only work with their own kind: an old If won't find a new End. So a Block's flow
    /// Commands are converted all together or not at all.
    /// </summary>
    public static class LegacyCommandConverter
    {
        /// <summary>
        /// What <see cref="HyphrationMigration.Kind"/> says for these conversions.
        /// </summary>
        public const string MigrationKind = "Command in Block";

        private const string LegacyListField = "_legacyCommandList";
        private const string HyphommandsField = "_hyphommands";
        private const string SlotsField = "_hyphommandSlots";

        /// <summary>
        /// One legacy Command type, its successor, and which saved fields move where. Paths
        /// are legacy field name to Hyphommand field name.
        /// </summary>
        private sealed class Conversion
        {
            public Type Hyphommand;
            public (string from, string to)[] Fields = Array.Empty<(string, string)>();

            /// <summary>
            /// For what can't be copied as it is. It gets the legacy Command and the new
            /// Hyphommand's property.
            /// </summary>
            public Action<SerializedObject, SerializedProperty> Adjust;

            /// <summary>
            /// For Commands that read another Command when they convert, which then has to
            /// still be there.
            /// </summary>
            public bool ConvertFirst;
        }

        private static readonly (string from, string to)[] ConditionFields =
        {
            ("_anyOrAllConditions", "_anyOrAllConditions"),
            ("_conditions", "_conditions")
        };

        private static readonly (string from, string to)[] RandomFields =
        {
            ("_variable", "_variable"),
            ("_minValue", "_minValue"),
            ("_maxValue", "_maxValue")
        };

        // What the Math Commands that turn one float into another have in common
        private static readonly (string from, string to)[] UnaryFields =
        {
            ("_inValue", "_inValue"),
            ("_outValue", "_outValue")
        };

        private static readonly Dictionary<Type, Conversion> Conversions =
            new Dictionary<Type, Conversion>
            {
                [typeof(Legacy.Comment)] = new Conversion
                {
                    Hyphommand = typeof(Comment),
                    Fields = new[]
                    {
                        ("_commenterName", "_commenterName"),
                        ("_commentText", "_commentText")
                    }
                },
                [typeof(Legacy.If)] = new Conversion
                {
                    Hyphommand = typeof(If),
                    Fields = ConditionFields
                },
                [typeof(Legacy.ElseIf)] = new Conversion
                {
                    Hyphommand = typeof(ElseIf),
                    Fields = ConditionFields
                },
                [typeof(Legacy.While)] = new Conversion
                {
                    Hyphommand = typeof(While),
                    Fields = ConditionFields
                },
                [typeof(Legacy.Else)] = new Conversion { Hyphommand = typeof(Else) },
                [typeof(Legacy.End)] = new Conversion { Hyphommand = typeof(End) },
                [typeof(Legacy.Break)] = new Conversion { Hyphommand = typeof(Break) },
                [typeof(Legacy.LoopRange)] = new Conversion
                {
                    Hyphommand = typeof(LoopRange),
                    Fields = new[]
                    {
                        ("startingValue", "_startingValue"),
                        ("endValue", "_endValue"),
                        ("counter", "_counter"),
                        ("step", "_step")
                    }
                },
                [typeof(Legacy.Wait)] = new Conversion
                {
                    Hyphommand = typeof(Wait),
                    Fields = new[] { ("_duration", "_duration") },
                    Adjust = OldLiteral("durationOLD", "_duration", "floatVal")
                },
                [typeof(Legacy.WaitFrames)] = new Conversion
                {
                    Hyphommand = typeof(WaitFrames),
                    Fields = new[] { ("frameCount", "_frameCount") }
                },
                [typeof(Legacy.Label)] = new Conversion
                {
                    Hyphommand = typeof(Label),
                    Fields = new[] { ("_key", "_key") },
                    Adjust = OldLiteral("key", "_key", "stringVal")
                },
                [typeof(Legacy.Jump)] = new Conversion
                {
                    Hyphommand = typeof(Jump),
                    Fields = new[] { ("_targetLabel", "_targetLabel") },
                    Adjust = CarryOldTargetLabel,
                    ConvertFirst = true
                },
                [typeof(Legacy.Stop)] = new Conversion { Hyphommand = typeof(Stop) },
                [typeof(Legacy.Quit)] = new Conversion { Hyphommand = typeof(Quit) },
                [typeof(Legacy.StopBlock)] = new Conversion
                {
                    Hyphommand = typeof(StopBlock),
                    Fields = new[]
                    {
                        ("flowchart", "_flowchart"),
                        ("blockName", "_blockName")
                    }
                },
                [typeof(Legacy.StopFlowchart)] = new Conversion
                {
                    Hyphommand = typeof(StopFlowchart),
                    Fields = new[]
                    {
                        ("stopParentFlowchart", "_stopParentFlowchart"),
                        ("targetFlowcharts", "_targetFlowcharts")
                    }
                },
                [typeof(Legacy.StopAllFlowcharts)] = new Conversion
                {
                    Hyphommand = typeof(StopAllFlowcharts),
                    Fields = new[]
                    {
                        ("_exceptions", "_exceptions"),
                        ("_excludePersistentFlowcharts", "_excludePersistentFlowcharts")
                    }
                },
                [typeof(Legacy.SetVariable)] = new Conversion
                {
                    Hyphommand = typeof(SetVariable),
                    Fields = new[]
                    {
                        ("_setOperator", "_setOperator"),
                        ("_anyVar", "_anyVar")
                    }
                },
                [typeof(Legacy.Reset)] = new Conversion
                {
                    Hyphommand = typeof(Reset),
                    Fields = new[]
                    {
                        ("resetCommands", "_resetCommands"),
                        ("resetVariables", "_resetVariables")
                    }
                },
                [typeof(Legacy.RandomInteger)] = new Conversion
                {
                    Hyphommand = typeof(RandomInteger),
                    Fields = RandomFields
                },
                [typeof(Legacy.RandomFloat)] = new Conversion
                {
                    Hyphommand = typeof(RandomFloat),
                    Fields = RandomFields
                },
                [typeof(Legacy.FromString)] = new Conversion
                {
                    Hyphommand = typeof(FromString),
                    Fields = new[]
                    {
                        ("_sourceString", "_sourceString"),
                        ("_outValue", "_outValue")
                    }
                },
                [typeof(Legacy.ToString)] = new Conversion
                {
                    Hyphommand = typeof(ToString),
                    Fields = new[]
                    {
                        ("_targetVariable", "_targetVariable"),
                        ("_outValue", "_outValue"),
                        ("_format", "_format")
                    }
                },
                [typeof(Legacy.StringToFloat)] = new Conversion
                {
                    Hyphommand = typeof(StringToFloat),
                    Fields = new[]
                    {
                        ("input", "_input"),
                        ("_output", "_output")
                    }
                },
                [typeof(Legacy.TextToFloat)] = new Conversion
                {
                    Hyphommand = typeof(TextToFloat),
                    Fields = new[]
                    {
                        ("hasTextField", "_hasTextField"),
                        ("_output", "_output")
                    }
                },
                [typeof(Legacy.ReadTextFile)] = new Conversion
                {
                    Hyphommand = typeof(ReadTextFile),
                    Fields = new[]
                    {
                        ("textFile", "_textFile"),
                        ("_stringVariable", "_stringVariable")
                    }
                },
                [typeof(Legacy.Call)] = new Conversion
                {
                    Hyphommand = typeof(Call),
                    Fields = new[]
                    {
                        ("_targetBlockReference", "_targetBlockReference"),
                        ("_startLabel", "_startLabel"),
                        ("_startIndex", "_startIndex"),
                        ("_callMode", "_callMode")
                    }
                },
                [typeof(Legacy.SendMessage)] = new Conversion
                {
                    Hyphommand = typeof(SendMessage),
                    Fields = new[]
                    {
                        ("messageTarget", "_messageTarget"),
                        ("_message", "_message")
                    },
                    Adjust = OldLiteral("messageOLD", "_message", "stringVal")
                },
#if ENABLE_INPUT_SYSTEM
                [typeof(Legacy.WaitForInputAction)] = new Conversion
                {
                    Hyphommand = typeof(WaitForInputAction),
                    Fields = new[]
                    {
                        ("_duration", "_duration"),
                        ("_inputActionRefs", "_inputActionRefs"),
                        ("_enableActionIfNeeded", "_enableActionIfNeeded")
                    },
                    Adjust = OldLiteral("durationOLD", "_duration", "floatVal")
                },
#endif
                [typeof(Legacy.TransformProperty)] = new Conversion
                {
                    Hyphommand = typeof(TransformProperty),
                    Fields = new[]
                    {
                        ("getOrSet", "_getOrSet"),
                        ("_property", "_property"),
                        ("_transformData", "_transformData"),
                        ("_inOutVar", "_inOutVar")
                    }
                },
                [typeof(Legacy.AnimatorProperty)] = InOut(typeof(AnimatorProperty), "_animatorData", "_inOutVar"),
                [typeof(Legacy.AudioClipProperty)] = InOut(typeof(AudioClipProperty), "_audioClipData"),
                [typeof(Legacy.AudioSourceProperty)] = InOut(typeof(AudioSourceProperty), "_audioSourceData"),
                [typeof(Legacy.Collider2DProperty)] = InOut(typeof(Collider2DProperty), "_collider2DData"),
                [typeof(Legacy.ColliderProperty)] = InOut(typeof(ColliderProperty), "_colliderData"),
                [typeof(Legacy.Collision2DProperty)] = InOut(typeof(Collision2DProperty), "_collision2DData"),
                [typeof(Legacy.CollisionProperty)] = InOut(typeof(CollisionProperty), "_collisionData"),
                [typeof(Legacy.ColorProperty)] = InOut(typeof(ColorProperty), "_colorData"),
                [typeof(Legacy.ControllerColliderHitProperty)] = InOut(typeof(ControllerColliderHitProperty), "_hitData"),
                [typeof(Legacy.GameObjectProperty)] = InOut(typeof(GameObjectProperty), "_gameObjectData"),
                [typeof(Legacy.MaterialProperty)] = InOut(typeof(MaterialProperty), "_materialData"),
                [typeof(Legacy.Matrix4x4Property)] = InOut(typeof(Matrix4x4Property), "_matrix4x4Data"),
                [typeof(Legacy.QuaternionProperty)] = InOut(typeof(QuaternionProperty), "_quaternionData"),
                [typeof(Legacy.SpriteProperty)] = InOut(typeof(SpriteProperty), "_spriteData"),
                [typeof(Legacy.TextureProperty)] = InOut(typeof(TextureProperty), "_textureData"),
                [typeof(Legacy.Vector2Property)] = InOut(typeof(Vector2Property), "_vector2Data"),
                [typeof(Legacy.Vector3Property)] = InOut(typeof(Vector3Property), "_vector3Data"),
                [typeof(Legacy.Vector4Property)] = InOut(typeof(Vector4Property), "_vector4Data"),
                [typeof(Legacy.RigidbodyProperty)] = InOut(typeof(RigidbodyProperty), "_rigidbodyData",
                    "_inOutVar"),
                [typeof(Legacy.Rigidbody2DProperty)] = InOut(typeof(Rigidbody2DProperty),
                    "_rigidbody2DData", "_inOutVar"),
                [typeof(Legacy.PhysicsBodyProperty)] = new Conversion
                {
                    Hyphommand = typeof(PhysicsBodyProperty),
                    Fields = new[]
                    {
                        ("getOrSet", "_getOrSet"),
                        ("_dimension", "_dimension"),
                        ("_property", "_property"),
                        ("_property2D", "_property2D"),
                        ("_rigidbodyData", "_rigidbodyData"),
                        ("_rigidbody2DData", "_rigidbody2DData"),
                        ("_inOutVar", "_inOutRef")
                    }
                },
                [typeof(Legacy.LoadScene)] = new Conversion
                {
                    Hyphommand = typeof(LoadScene),
                    Fields = new[]
                    {
                        ("_sceneName", "_sceneName"),
                        ("loadingImage", "_loadingImage")
                    },
                    Adjust = OldLiteral("sceneNameOLD", "_sceneName", "stringVal")
                },
                [typeof(Legacy.Abs)] = new Conversion { Hyphommand = typeof(Abs), Fields = UnaryFields },
                [typeof(Legacy.Exp)] = new Conversion { Hyphommand = typeof(Exp), Fields = UnaryFields },
                [typeof(Legacy.Inv)] = new Conversion { Hyphommand = typeof(Inv), Fields = UnaryFields },
                [typeof(Legacy.Neg)] = new Conversion { Hyphommand = typeof(Neg), Fields = UnaryFields },
                [typeof(Legacy.Sign)] = new Conversion { Hyphommand = typeof(Sign), Fields = UnaryFields },
                [typeof(Legacy.Sqrt)] = new Conversion { Hyphommand = typeof(Sqrt), Fields = UnaryFields },
                [typeof(Legacy.Curve)] = new Conversion
                {
                    Hyphommand = typeof(Curve),
                    Fields = UnaryFields.Append(("curve", "_curve")).ToArray()
                },
                [typeof(Legacy.Log)] = new Conversion
                {
                    Hyphommand = typeof(Log),
                    Fields = UnaryFields.Append(("mode", "_mode")).ToArray()
                },
                [typeof(Legacy.Trig)] = new Conversion
                {
                    Hyphommand = typeof(Trig),
                    Fields = UnaryFields.Append(("function", "_function")).ToArray()
                },
                [typeof(Legacy.Round)] = new Conversion
                {
                    Hyphommand = typeof(Round),
                    Fields = UnaryFields.Concat(new[]
                    {
                        ("_function", "_function"),
                        ("_decimalPlaces", "_decimalPlaces"),
                        ("_fixedDecimalPlaces", "_fixedDecimalPlaces"),
                        ("_stringOutValue", "_stringOutValue")
                    }).ToArray()
                },
                [typeof(Legacy.Clamp)] = new Conversion
                {
                    Hyphommand = typeof(Clamp),
                    Fields = new[]
                    {
                        ("mode", "_mode"),
                        ("lower", "_lower"),
                        ("upper", "_upper"),
                        ("value", "_value"),
                        ("outValue", "_outValue")
                    }
                },
                [typeof(Legacy.Lerp)] = new Conversion
                {
                    Hyphommand = typeof(Lerp),
                    Fields = new[]
                    {
                        ("mode", "_mode"),
                        ("a", "_a"),
                        ("b", "_b"),
                        ("percentage", "_percentage"),
                        ("outValue", "_outValue")
                    }
                },
                [typeof(Legacy.InvLerp)] = new Conversion
                {
                    Hyphommand = typeof(InvLerp),
                    Fields = new[]
                    {
                        ("clampResult", "_clampResult"),
                        ("a", "_a"),
                        ("b", "_b"),
                        ("value", "_value"),
                        ("outValue", "_outValue")
                    }
                },
                [typeof(Legacy.Map)] = new Conversion
                {
                    Hyphommand = typeof(Map),
                    Fields = new[]
                    {
                        ("initialRangeLower", "_initialRangeLower"),
                        ("initialRangeUpper", "_initialRangeUpper"),
                        ("value", "_value"),
                        ("newRangeLower", "_newRangeLower"),
                        ("newRangeUpper", "_newRangeUpper"),
                        ("outValue", "_outValue")
                    }
                },
                [typeof(Legacy.MinMax)] = new Conversion
                {
                    Hyphommand = typeof(MinMax),
                    Fields = new[]
                    {
                        ("function", "_function"),
                        ("inLHSValue", "_inLhsValue"),
                        ("inRHSValue", "_inRhsValue"),
                        ("outValue", "_outValue")
                    }
                },
                [typeof(Legacy.Pow)] = new Conversion
                {
                    Hyphommand = typeof(Pow),
                    Fields = new[]
                    {
                        ("baseValue", "_baseValue"),
                        ("exponentValue", "_exponentValue"),
                        ("outValue", "_outValue")
                    }
                },
                [typeof(Legacy.ToInt)] = new Conversion
                {
                    Hyphommand = typeof(ToInt),
                    Fields = new[]
                    {
                        ("function", "_function"),
                        ("inValue", "_inValue"),
                        ("outValue", "_outValue")
                    }
                },
                [typeof(Legacy.Vector3Arithmetic)] = new Conversion
                {
                    Hyphommand = typeof(Vector3Arithmetic),
                    Fields = new[]
                    {
                        ("_lhs", "_lhs"),
                        ("_rhs", "_rhs"),
                        ("_outputVar", "_outputVar"),
                        ("_operation", "_operation")
                    }
                },
                [typeof(Legacy.Vector3Fields)] = new Conversion
                {
                    Hyphommand = typeof(Vector3Fields),
                    Fields = new[]
                    {
                        ("_getOrSet", "_getOrSet"),
                        ("_vec3Var", "_vec3Var"),
                        ("_x", "_x"),
                        ("_y", "_y"),
                        ("_z", "_z")
                    }
                },
                [typeof(Legacy.Vector3Normalise)] = new Conversion
                {
                    Hyphommand = typeof(Vector3Normalise),
                    Fields = new[]
                    {
                        ("vecThreeIn", "_vecThreeIn"),
                        ("_vecThreeOut", "_vecThreeOut")
                    }
                },
                [typeof(Legacy.Vector3ToVector2)] = new Conversion
                {
                    Hyphommand = typeof(Vector3ToVector2),
                    Fields = new[]
                    {
                        ("_vecThree", "_vecThree"),
                        ("_vecTwo", "_vecTwo")
                    }
                },
            };

        // Most Property Commands only differ in what their target's data is called
        private static Conversion InOut(Type hyphommand, string dataField,
            string legacyInOutField = "_inOutRef")
        {
            return new Conversion
            {
                Hyphommand = hyphommand,
                Fields = new[]
                {
                    ("getOrSet", "_getOrSet"),
                    ("_property", "_property"),
                    (dataField, dataField),
                    (legacyInOutField, "_inOutRef")
                }
            };
        }

        // What every Command has, whatever its type
        private static readonly (string from, string to)[] CommonFields =
        {
            ("_itemId", "_itemId"),
            ("_indentLevel", "_indentLevel")
        };

        // Some settings used to be plain values that the legacy Commands move into their data
        // when they get enabled, which inactive Commands never do. An old value that's still
        // there wins, as it does for the legacy Command.
        private static Action<SerializedObject, SerializedProperty> OldLiteral(
            string legacyField, string dataField, string literalField)
        {
            return (legacy, hyphommand) =>
            {
                SerializedProperty old = legacy.FindProperty(legacyField);
                SerializedProperty data = hyphommand.FindPropertyRelative(dataField);
                if (old == null || data == null)
                {
                    return;
                }

                SerializedProperty value = data.FindPropertyRelative("_value");
                SerializedProperty literal = data.FindPropertyRelative(literalField);
                if (old.propertyType == SerializedPropertyType.Float && old.floatValue != 0f)
                {
                    value.floatValue = old.floatValue;
                    literal.floatValue = 0f;
                }
                else if (old.propertyType == SerializedPropertyType.String &&
                    !string.IsNullOrEmpty(old.stringValue))
                {
                    value.stringValue = old.stringValue;
                    literal.stringValue = string.Empty;
                }
            };
        }

        // Jump used to point at the Label itself, and now names it
        private static void CarryOldTargetLabel(SerializedObject legacy,
            SerializedProperty hyphommand)
        {
            var oldLabel = legacy.FindProperty("targetLabelOLD")?.objectReferenceValue
                as Legacy.Label;
            if (oldLabel == null)
            {
                return;
            }

            SerializedProperty target = hyphommand.FindPropertyRelative("_targetLabel");
            target.FindPropertyRelative("_value").stringValue = oldLabel.Key;
            target.FindPropertyRelative("stringVal").stringValue = string.Empty;
        }

        /// <summary>
        /// How many Commands <see cref="MigrateFlowchart"/> would convert.
        /// </summary>
        public static int CountMigratable(Flowchart flowchart)
        {
            return flowchart == null ?
                0 :
                CollectMigratable(flowchart, warn: false).Count;
        }

        /// <summary>
        /// Gives each Command of the Flowchart's Blocks that has a Hyphommand successor that
        /// successor, in the same place, and destroys the legacy component. Commands inherited
        /// from a prefab are left alone, since an instance or variant can't remove components
        /// that belong to the prefab; the prefab itself is where those get migrated. The same
        /// goes for the flow Commands of a Block when any of them can't be converted. Returns how
        /// many Commands were converted, and describes each one in
        /// <paramref name="migrations"/> if it's given. Run it before the variables are
        /// migrated, as Commands may refer to legacy Variable components, which that destroys.
        /// </summary>
        public static int MigrateFlowchart(Flowchart flowchart, bool recordUndo,
            List<HyphrationMigration> migrations = null)
        {
            if (flowchart == null)
            {
                return 0;
            }

            List<Planned> planned = CollectMigratable(flowchart, warn: true, migrations);
            planned = planned.OrderBy(plan => plan.Conversion.ConvertFirst ? 0 : 1).ToList();
            for (int i = 0; i < planned.Count; i++)
            {
                Planned plan = planned[i];
                int index = IndexOf(plan.Block, plan.Legacy);
                string fromType = plan.Legacy.GetType().Name;

                Convert(plan.Block, plan.Legacy, index, plan.Conversion, recordUndo);
                migrations?.Add(new HyphrationMigration
                {
                    Key = $"{plan.Block.BlockName}, command #{index}",
                    Kind = MigrationKind,
                    FromType = $"{fromType} (legacy)",
                    // ^Both usually share a short name, so say which is which
                    ToType = $"{plan.Conversion.Hyphommand.Name} (Hyphommand)",
                    Source = flowchart.name
                });
            }

            return planned.Count;
        }

        private sealed class Planned
        {
            public Block Block;
            public Command Legacy;
            public Conversion Conversion;
        }

        private static List<Planned> CollectMigratable(Flowchart flowchart, bool warn,
            List<HyphrationMigration> migrations = null)
        {
            var results = new List<Planned>();
            Block[] blocks = flowchart.GetComponentsInChildren<Block>(true);
            foreach (Block block in blocks)
            {
                if (block == null || !ReferenceEquals(block.ParentFlowchart, flowchart))
                {
                    continue;
                }

                CollectFrom(block, flowchart, warn, migrations, results);
            }

            return results;
        }

        private static void CollectFrom(Block block, Flowchart flowchart, bool warn,
            List<HyphrationMigration> migrations, List<Planned> results)
        {
            var legacyCommands = new List<Command>();
            foreach (ICommand commandEl in block.CommandList)
            {
                if (commandEl is Command legacy && legacy != null)
                {
                    legacyCommands.Add(legacy);
                }
            }

            bool flowCantChange = legacyCommands.Exists(
                legacy => IsFlowStructure(legacy) && !CanConvert(legacy));
            foreach (Command legacy in legacyCommands)
            {
                if (!Conversions.TryGetValue(legacy.GetType(), out Conversion conversion))
                {
                    continue;
                }

                string skipReason = null;
                if (IsInherited(legacy))
                {
                    skipReason = "Inherited, so it has to be migrated in " + WhereItComesFrom(legacy);
                }
                else if (flowCantChange && IsFlowStructure(legacy))
                {
                    skipReason = "Another flow Command of this Block (If, Else, End, a loop " +
                        "or Break) can't be converted, and they have to change together";
                }

                if (skipReason == null)
                {
                    results.Add(new Planned { Block = block, Legacy = legacy, Conversion = conversion });
                    continue;
                }

                if (warn)
                {
                    LogSkipped(block, flowchart, legacy, skipReason, migrations);
                }
            }
        }

        private static bool IsFlowStructure(Command command)
        {
            return command is Condition ||
                command is Legacy.Else ||
                command is Legacy.End ||
                command is Legacy.Break;
        }

        // Whether it's a Command that gets converted, and one that's possible to
        private static bool CanConvert(Command command)
        {
            return Conversions.ContainsKey(command.GetType()) && !IsInherited(command);
        }

        // A Command the instance (or variant) added itself can be replaced right there. One
        // inherited from the prefab can't be removed by an instance.
        private static bool IsInherited(Command command)
        {
            return PrefabUtility.IsPartOfPrefabInstance(command) &&
                !PrefabUtility.IsAddedComponentOverride(command);
        }

        private static string WhereItComesFrom(Command command)
        {
            UnityObj source = PrefabUtility.GetCorrespondingObjectFromSource(command);
            return source != null ?
                $"'{AssetDatabase.GetAssetPath(source)}'" :
                "the prefab it comes from";
        }

        private static void LogSkipped(Block block, Flowchart flowchart, Command legacy,
            string reason, List<HyphrationMigration> migrations)
        {
            string logMessage = $"Skipped {legacy.GetType().Name} on Block " +
                $"'{block.BlockName}' of '{flowchart.name}': {reason}.";
            Debug.LogWarning(logMessage, block);
            migrations?.Add(new HyphrationMigration
            {
                Key = $"{block.BlockName}, command #{IndexOf(block, legacy)}",
                Kind = MigrationKind,
                FromType = $"{legacy.GetType().Name} (legacy)",
                Source = flowchart.name,
                SkipReason = reason
            });
        }

        private static int IndexOf(Block block, Command legacy)
        {
            IReadOnlyList<ICommand> commands = block.CommandList;
            for (int i = 0; i < commands.Count; i++)
            {
                if (ReferenceEquals(commands[i], legacy))
                {
                    return i;
                }
            }

            return -1;
        }

        private static void Convert(Block block, Command legacy, int index,
            Conversion conversion, bool recordUndo)
        {
            if (recordUndo)
            {
                Undo.SetCurrentGroupName("Migrate Command");
            }

            var blockObject = new SerializedObject(block);
            var legacyObject = new SerializedObject(legacy);

            RemoveFromLegacyList(blockObject, legacy);
            int position = InsertHyphommand(blockObject, conversion.Hyphommand, index);
            Apply(blockObject, recordUndo);

            // The managed reference has to exist in the data before its fields can be reached
            blockObject.Update();
            SerializedProperty hyphommand = blockObject.FindProperty(HyphommandsField)
                .GetArrayElementAtIndex(position);

            hyphommand.FindPropertyRelative("_enabled").boolValue = legacy.enabled;
            for (int i = 0; i < CommonFields.Length; i++)
            {
                CopyField(legacyObject, CommonFields[i].from, hyphommand, CommonFields[i].to,
                    ApplyThenUpdateBlock);
            }
            for (int i = 0; i < conversion.Fields.Length; i++)
            {
                CopyField(legacyObject, conversion.Fields[i].from, hyphommand,
                    conversion.Fields[i].to, ApplyThenUpdateBlock);
            }
            conversion.Adjust?.Invoke(legacyObject, hyphommand);

            Apply(blockObject, recordUndo);
            void ApplyThenUpdateBlock()
            {
                Apply(blockObject, recordUndo);
                blockObject.Update();
            }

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

        private static void RemoveFromLegacyList(SerializedObject blockObject, Command legacy)
        {
            SerializedProperty list = blockObject.FindProperty(LegacyListField);
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(i);
                if (element.objectReferenceValue == legacy)
                {
                    // Deleting an element that holds a reference only clears it, so clear
                    // it first to have it removed
                    element.objectReferenceValue = null;
                    list.DeleteArrayElementAtIndex(i);
                    return;
                }
            }
        }

        // The slots are the indexes the Hyphommands take in the full order, ascending, so the
        // new one goes in front of every Hyphommand that comes later. Returns where it went.
        private static int InsertHyphommand(SerializedObject blockObject, Type type, int index)
        {
            SerializedProperty hyphommands = blockObject.FindProperty(HyphommandsField);
            SerializedProperty slots = blockObject.FindProperty(SlotsField);

            int position = 0;
            while (position < slots.arraySize &&
                slots.GetArrayElementAtIndex(position).intValue < index)
            {
                position++;
            }

            hyphommands.InsertArrayElementAtIndex(position);
            hyphommands.GetArrayElementAtIndex(position).managedReferenceValue =
                Activator.CreateInstance(type);
            slots.InsertArrayElementAtIndex(position);
            slots.GetArrayElementAtIndex(position).intValue = index;
            return position;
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
            SerializedProperty hyphommand, string toName, Action flush)
        {
            SerializedProperty source = from.FindProperty(fromName);
            SerializedProperty destination = hyphommand.FindPropertyRelative(toName);
            UnityObj context = from.targetObject;
            string fromTargetType = context.GetType().Name;
            if (source == null || destination == null)
            {
                string notFound = $"Couldn't carry over '{fromName}' from " +
                    $"{fromTargetType}: field not found.";
                Debug.LogWarning(notFound, context);
                return;
            }

            var problems = new List<string>();
            if (!SerializedPropertyCopier.Copy(source, destination, problems, flush))
            {
                string problemsToLog = string.Join("\n  - ", problems);
                string notCopied = $"Couldn't fully carry over '{fromName}' from " +
                    $"{fromTargetType}:\n  - {problemsToLog}";
                Debug.LogWarning(notCopied, context);
            }
        }
    }
}
