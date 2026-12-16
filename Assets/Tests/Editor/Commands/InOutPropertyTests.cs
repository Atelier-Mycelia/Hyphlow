using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.MyceliariumInt;
using NUnit.Framework;
using UnityEngine;
using AssetDatabase = UnityEditor.AssetDatabase;
using ImportAssetOptions = UnityEditor.ImportAssetOptions;
using MonoScript = UnityEditor.MonoScript;
using PrefabUtility = UnityEditor.PrefabUtility;
using UnityObj = UnityEngine.Object;
using GetSet = AtMycelia.Hyphlow.BaseVariableProperty.GetSet;
using TransformProperty = AtMycelia.Hyphlow.Legacy.TransformProperty;
using AnimatorProperty = AtMycelia.Hyphlow.Legacy.AnimatorProperty;
using AudioClipProperty = AtMycelia.Hyphlow.Legacy.AudioClipProperty;
using AudioSourceProperty = AtMycelia.Hyphlow.Legacy.AudioSourceProperty;
using Collider2DProperty = AtMycelia.Hyphlow.Legacy.Collider2DProperty;
using ColliderProperty = AtMycelia.Hyphlow.Legacy.ColliderProperty;
using Collision2DProperty = AtMycelia.Hyphlow.Legacy.Collision2DProperty;
using CollisionProperty = AtMycelia.Hyphlow.Legacy.CollisionProperty;
using ColorProperty = AtMycelia.Hyphlow.Legacy.ColorProperty;
using ControllerColliderHitProperty = AtMycelia.Hyphlow.Legacy.ControllerColliderHitProperty;
using GameObjectProperty = AtMycelia.Hyphlow.Legacy.GameObjectProperty;
using MaterialProperty = AtMycelia.Hyphlow.Legacy.MaterialProperty;
using Matrix4x4Property = AtMycelia.Hyphlow.Legacy.Matrix4x4Property;
using QuaternionProperty = AtMycelia.Hyphlow.Legacy.QuaternionProperty;
using SpriteProperty = AtMycelia.Hyphlow.Legacy.SpriteProperty;
using TextureProperty = AtMycelia.Hyphlow.Legacy.TextureProperty;
using Vector2Property = AtMycelia.Hyphlow.Legacy.Vector2Property;
using Vector3Property = AtMycelia.Hyphlow.Legacy.Vector3Property;
using Vector4Property = AtMycelia.Hyphlow.Legacy.Vector4Property;
using RigidbodyProperty = AtMycelia.Hyphlow.Legacy.RigidbodyProperty;
using Rigidbody2DProperty = AtMycelia.Hyphlow.Legacy.Rigidbody2DProperty;

namespace VScriptingTests.Commands
{
    /// <summary>
    /// Each command starts out the way Fungus saved it, pointing straight at legacy Variable
    /// components that have no IDs yet. After Hyphration has migrated those, the command has
    /// to work on what replaced them, and none of them may have been left behind for it.
    /// </summary>
    public class InOutPropertyTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private readonly List<UnityObj> _madeObjects = new List<UnityObj>();

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("InOutPropertyTests");
            _flowchart = _go.AddComponent<Flowchart>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
            foreach (UnityObj made in _madeObjects)
            {
                UnityObj.DestroyImmediate(made);
            }
            _madeObjects.Clear();
            AssetDatabase.DeleteAsset(SavedPrefabPath);
        }

        [Test]
        public void Vector2_GetMagnitude()
        {
            var target = AddLegacy<Vector2Variable>("vector");
            target.Value = new Vector2(3f, 4f);
            var output = AddLegacy<FloatVariable>("result");
            var command = AddCommand<Vector2Property>(GetSet.Get, Vector2Property.Property.Magnitude);
            SetField(command, "_oldVector2Var", target);
            SetField(command, "_oldInOutVar", output);

            MigrateThenRun(command);

            Assert.AreEqual(5.0, NumberIn("result"), 0.0001);
        }

        [Test]
        public void Vector3_SetX_ChangesTheTargetVariable()
        {
            var target = AddLegacy<Vector3Variable>("position");
            target.Value = new Vector3(1f, 2f, 3f);
            var input = AddLegacy<FloatVariable>("x");
            input.Value = 9f;
            var command = AddCommand<Vector3Property>(GetSet.Set, Vector3Property.Property.X);
            SetField(command, "_oldVector3Var", target);
            SetField(command, "_oldInOutVar", input);

            MigrateThenRun(command);

            Assert.AreEqual(new Vector3(9f, 2f, 3f), AsVector3(ValueOf("position")));
        }

        [Test]
        public void Vector4_GetW_FromAValueGivenDirectly()
        {
            var output = AddLegacy<FloatVariable>("w");
            var command = AddCommand<Vector4Property>(GetSet.Get, Vector4Property.Property.W);
            GetField<Vector4Data>(command, "_vector4Data").Value = new Vector4(1f, 2f, 3f, 4f);
            SetField(command, "_oldInOutVar", output);

            MigrateThenRun(command);

            Assert.AreEqual(4.0, NumberIn("w"), 0.0001);
        }

        [Test]
        public void Color_SetA_ChangesTheTargetVariable()
        {
            var target = AddLegacy<ColorVariable>("tint");
            target.Value = Color.white;
            var input = AddLegacy<FloatVariable>("alpha");
            input.Value = 0.5f;
            var command = AddCommand<ColorProperty>(GetSet.Set, ColorProperty.Property.A);
            SetField(command, "_oldColorVar", target);
            SetField(command, "_oldInOutVar", input);

            MigrateThenRun(command);

            Assert.AreEqual(new Color(1f, 1f, 1f, 0.5f), (Color)ValueOf("tint"));
        }

        [Test]
        public void GameObject_GetLayer()
        {
            var other = new GameObject("Layered") { layer = 5 };
            _madeObjects.Add(other);
            var target = AddLegacy<GameObjectVariable>("thing");
            target.Value = other;
            var output = AddLegacy<IntegerVariable>("layer");
            var command = AddCommand<GameObjectProperty>(GetSet.Get, GameObjectProperty.Property.Layer);
            SetField(command, "_oldGameObjectVar", target);
            SetField(command, "_oldInOutVar", output);

            MigrateThenRun(command);

            Assert.AreEqual(5.0, NumberIn("layer"));
        }

        [Test]
        public void Material_GetRenderQueue()
        {
            var material = new Material(Shader.Find("Sprites/Default")) { renderQueue = 2100 };
            _madeObjects.Add(material);
            var target = AddLegacy<MaterialVariable>("material");
            target.Value = material;
            var output = AddLegacy<IntegerVariable>("queue");
            var command = AddCommand<MaterialProperty>(GetSet.Get, MaterialProperty.Property.RenderQueue);
            SetField(command, "_oldMaterialVar", target);
            SetField(command, "_oldInOutVar", output);

            MigrateThenRun(command);

            Assert.AreEqual(2100.0, NumberIn("queue"));
        }

        [Test]
        public void Sprite_GetPixelsPerUnit()
        {
            Texture2D texture = MakeTexture();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 4f, 4f), Vector2.zero, 50f);
            _madeObjects.Add(sprite);
            var target = AddLegacy<SpriteVariable>("sprite");
            target.Value = sprite;
            var output = AddLegacy<FloatVariable>("ppu");
            var command = AddCommand<SpriteProperty>(GetSet.Get, SpriteProperty.Property.PixelsPerUnit);
            SetField(command, "_oldSpriteVar", target);
            SetField(command, "_oldInOutVar", output);

            MigrateThenRun(command);

            Assert.AreEqual(50.0, NumberIn("ppu"), 0.0001);
        }

        [Test]
        public void Texture_SetAnisoLevel()
        {
            Texture2D texture = MakeTexture();
            var target = AddLegacy<TextureVariable>("texture");
            target.Value = texture;
            var input = AddLegacy<IntegerVariable>("aniso");
            input.Value = 3;
            var command = AddCommand<TextureProperty>(GetSet.Set, TextureProperty.Property.AnisoLevel);
            SetField(command, "_oldTextureVar", target);
            SetField(command, "_oldInOutVar", input);

            MigrateThenRun(command);

            Assert.AreEqual(3, texture.anisoLevel);
        }

        [Test]
        public void AudioClip_GetChannels()
        {
            AudioClip clip = AudioClip.Create("InOutPropertyTests", 100, 2, 1000, false);
            _madeObjects.Add(clip);
            var output = AddLegacy<IntegerVariable>("channels");
            var command = AddCommand<AudioClipProperty>(GetSet.Get, AudioClipProperty.Property.Channels);
            GetField<AudioClipData>(command, "_audioClipData").Value = clip;
            SetField(command, "_oldInOutVar", output);

            MigrateThenRun(command);

            Assert.AreEqual(2.0, NumberIn("channels"));
        }

        [Test]
        public void AudioSource_SetVolume()
        {
            var source = _go.AddComponent<AudioSource>();
            var target = AddLegacy<AudioSourceVariable>("source");
            target.Value = source;
            var input = AddLegacy<FloatVariable>("volume");
            input.Value = 0.25f;
            var command = AddCommand<AudioSourceProperty>(GetSet.Set, AudioSourceProperty.Property.Volume);
            SetField(command, "_oldAudioSourceVar", target);
            SetField(command, "_oldInOutVar", input);

            MigrateThenRun(command);

            Assert.AreEqual(0.25f, source.volume, 0.0001f);
        }

        // Fungus could do this, but Hyphlow's TransformProperty skipped rotations
        [Test]
        public void Transform_GetRotation_FromATransformVariable()
        {
            var other = new GameObject("Rotated");
            _madeObjects.Add(other);
            other.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var target = AddLegacy<TransformVariable>("thing");
            target.Value = other.transform;
            var output = AddLegacy<QuaternionVariable>("rotation");
            var command = AddCommand<TransformProperty>(GetSet.Get, TransformProperty.Property.Rotation);
            var data = GetField<TransformData>(command, "_transformData");
            data.transformRef = target;
            // As loading it would, which queues the link for Hyphration to carry over
            data.OnAfterDeserialize();
            SetField(command, "_oldInOutVar", output);

            MigrateThenRun(command);

            Assert.AreEqual(0f, Quaternion.Angle(other.transform.rotation, (Quaternion)ValueOf("rotation")),
                0.01f);
        }

        [Test]
        public void Transform_SetParent()
        {
            var parent = new GameObject("Parent");
            _madeObjects.Add(parent);
            var input = AddLegacy<TransformVariable>("parent");
            input.Value = parent.transform;
            var command = AddCommand<TransformProperty>(GetSet.Set, TransformProperty.Property.Parent);
            var child = new GameObject("Child");
            _madeObjects.Add(child);
            GetField<TransformData>(command, "_transformData").Value = child.transform;
            SetField(command, "_oldInOutVar", input);

            MigrateThenRun(command);

            Assert.AreSame(parent.transform, child.transform.parent);
        }

        [Test]
        public void Animator_SetSpeed()
        {
            var animator = _go.AddComponent<Animator>();
            var target = AddLegacy<AnimatorVariable>("animator");
            target.Value = animator;
            var input = AddLegacy<FloatVariable>("speed");
            input.Value = 2.5f;
            var command = AddCommand<AnimatorProperty>(GetSet.Set, AnimatorProperty.Property.Speed);
            SetField(command, "_oldAnimatorVar", target);
            SetField(command, "_oldInOutVar", input);

            MigrateThenRun(command);

            Assert.AreEqual(2.5f, animator.speed, 0.0001f);
        }

        [Test]
        public void Collider_SetIsTrigger_OnAColliderVariable()
        {
            var collider = _go.AddComponent<BoxCollider>();
            var target = AddLegacy<ColliderVariable>("collider");
            target.Value = collider;
            var input = AddLegacy<BooleanVariable>("trigger");
            input.Value = true;
            var command = AddCommand<ColliderProperty>(GetSet.Set, ColliderProperty.Property.IsTrigger);
            LinkAsLoadingWould(GetField<ColliderThreeDData>(command, "_colliderData"), "colliderRef", target);
            SetField(command, "_oldInOutVar", input);

            MigrateThenRun(command);

            Assert.IsTrue(collider.isTrigger);
        }

        // ColliderTwoDData used to keep this link as a 3D ColliderVariable, so Fungus's got lost
        [Test]
        public void Collider2D_GetIsTrigger_FromACollider2DVariable()
        {
            var collider = _go.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            var target = AddLegacy<Collider2DVariable>("collider");
            target.Value = collider;
            var output = AddLegacy<BooleanVariable>("trigger");
            var command = AddCommand<Collider2DProperty>(GetSet.Get, Collider2DProperty.Property.IsTrigger);
            LinkAsLoadingWould(GetField<ColliderTwoDData>(command, "_collider2DData"), "collider2DRef",
                target);
            SetField(command, "_oldInOutVar", output);

            MigrateThenRun(command);

            Assert.AreEqual(true, ValueOf("trigger"));
        }

        [Test]
        public void Collider2D_SetOffset()
        {
            var collider = _go.AddComponent<BoxCollider2D>();
            var input = AddLegacy<Vector2Variable>("offset");
            input.Value = new Vector2(1f, 2f);
            var command = AddCommand<Collider2DProperty>(GetSet.Set, Collider2DProperty.Property.Offset);
            GetField<ColliderTwoDData>(command, "_collider2DData").Value = collider;
            SetField(command, "_oldInOutVar", input);

            MigrateThenRun(command);

            Assert.AreEqual(new Vector2(1f, 2f), collider.offset);
        }

        [Test]
        public void Quaternion_GetEulerAngles_FromAQuaternionVariable()
        {
            var target = AddLegacy<QuaternionVariable>("rotation");
            target.Value = Quaternion.Euler(0f, 90f, 0f);
            var output = AddLegacy<Vector3Variable>("angles");
            var command = AddCommand<QuaternionProperty>(GetSet.Get, QuaternionProperty.Property.EulerAngles);
            LinkAsLoadingWould(GetField<QuaternionData>(command, "_quaternionData"), "quaternionRef", target);
            SetField(command, "_oldInOutVar", output);

            MigrateThenRun(command);

            Assert.AreEqual(90f, AsVector3(ValueOf("angles")).y, 0.01f);
        }

        [Test]
        public void Quaternion_SetW_OnAValueGivenByFungus()
        {
            var input = AddLegacy<FloatVariable>("w");
            input.Value = 0.5f;
            var command = AddCommand<QuaternionProperty>(GetSet.Set, QuaternionProperty.Property.W);
            var data = GetField<QuaternionData>(command, "_quaternionData");
            data.quaternionVal = new Quaternion(1f, 2f, 3f, 4f);
            data.OnAfterDeserialize();
            SetField(command, "_oldInOutVar", input);

            MigrateThenRun(command);

            Assert.AreEqual(new Quaternion(1f, 2f, 3f, 0.5f), data.Value);
        }

        [Test]
        public void Vector4_FungusValue_CarriesOver()
        {
            var output = AddLegacy<FloatVariable>("y");
            var command = AddCommand<Vector4Property>(GetSet.Get, Vector4Property.Property.Y);
            var data = GetField<Vector4Data>(command, "_vector4Data");
            data.vector4Val = new Vector4(1f, 2f, 3f, 4f);
            data.OnAfterDeserialize();
            SetField(command, "_oldInOutVar", output);

            MigrateThenRun(command);

            Assert.AreEqual(2.0, NumberIn("y"), 0.0001);
        }

        // Nothing can make a Collision outside of the physics engine, so these check what
        // the command gets linked to rather than run it
        [Test]
        public void Collision_FungusVariable_BecomesATypedTarget()
        {
            var target = AddLegacy<CollisionVariable>("hit");
            var output = AddLegacy<Vector3Variable>("velocity");
            var command = AddCommand<CollisionProperty>(GetSet.Get, CollisionProperty.Property.RelativeVelocity);
            SetField(command, "_oldCollisionVar", target);
            SetField(command, "_oldInOutVar", output);

            HyphrationMigrators.Migrate(_flowchart, new HyphrationLogEntry());

            CollectionAssert.IsEmpty(_go.GetComponents<Variable>());
            IVariable migrated = GetField<CollisionData>(command, "_collisionData").VarRef;
            Assert.IsInstanceOf<CollisionThreeDMuscariable>(migrated);
            StringAssert.DoesNotStartWith("Error", command.GetSummary(),
                "A Collision variable is empty until something collides, which is fine");
        }

        [Test]
        public void Collision_WithAnEmptyVariable_ReportsItWhenRun()
        {
            Muscariable hit = _flowchart.AddNewVariableOfContentType<UnityEngine.Collision>("hit", null);
            Muscariable output = _flowchart.AddNewVariableOfContentType<Vector3>("velocity", Vector3.one);
            var command = AddCommand<CollisionProperty>(GetSet.Get, CollisionProperty.Property.RelativeVelocity);
            GetField<CollisionData>(command, "_collisionData").VarRef = hit;
            GetField<VariableReference>(command, "_inOutRef").Variable = output;

            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex("hit has no Collision in it"));
            command.OnEnter();

            Assert.AreEqual(Vector3.one, (Vector3)output.BoxedValue);
        }

        [Test]
        public void CollisionTypes_GetTheirOwnVariables()
        {
            Assert.IsInstanceOf<CollisionThreeDMuscariable>(
                _flowchart.AddNewVariableOfContentType<UnityEngine.Collision>("a", null));
            Assert.IsInstanceOf<CollisionTwoDMuscariable>(
                _flowchart.AddNewVariableOfContentType<Collision2D>("b", null));
            Assert.IsInstanceOf<ControllerColliderHitMuscariable>(
                _flowchart.AddNewVariableOfContentType<ControllerColliderHit>("c", null));
        }

        [Test]
        public void FungusFieldNames_StillLoad()
        {
            var command = LoadSaved<ColorProperty>(
                "property: 3\n" +
                "colorVar: {fileID: #0}\n" +
                "inOutVar: {fileID: #1}",
                typeof(ColorVariable), typeof(FloatVariable));

            Assert.AreEqual(ColorProperty.Property.A, GetField<ColorProperty.Property>(command, "_property"));
            Assert.AreSame(command.GetComponent<ColorVariable>(),
                GetField<ColorVariable>(command, "_oldColorVar"));
            Assert.AreSame(command.GetComponent<FloatVariable>(),
                GetField<Variable>(command, "_oldInOutVar"));
        }

        // Hyphlow renamed some of the fields before they got replaced
        [Test]
        public void EarlierHyphlowFieldNames_StillLoad()
        {
            var command = LoadSaved<SpriteProperty>(
                "_property: 1\n" +
                "_spriteVar: {fileID: #0}\n" +
                "_inOutVar: {fileID: #1}",
                typeof(SpriteVariable), typeof(FloatVariable));

            Assert.AreEqual(SpriteProperty.Property.PixelsPerUnit,
                GetField<SpriteProperty.Property>(command, "_property"));
            Assert.AreSame(command.GetComponent<SpriteVariable>(),
                GetField<SpriteVariable>(command, "_oldSpriteVar"));
            Assert.AreSame(command.GetComponent<FloatVariable>(),
                GetField<Variable>(command, "_oldInOutVar"));
        }

        // Its reference was already called _inOutVar, which is also a former name of the base
        // class's old field. Each has to keep its own.
        [Test]
        public void EarlierHyphlowTransformFields_StillLoad()
        {
            var command = LoadSaved<TransformProperty>(
                "_inOutVar:\n" +
                "  _itemId: 6\n" +
                "  _owningSource: {fileID: 0}\n" +
                "_inOutVarOld: {fileID: #0}",
                typeof(Vector3Variable));

            Assert.AreEqual(6, GetField<VariableReference>(command, "_inOutVar").ItemId);
            Assert.AreSame(command.GetComponent<Vector3Variable>(),
                GetField<Variable>(command, "_oldInOutVarOfTransform"));
        }

        [Test]
        public void EarlierHyphlowTransformVariable_GetsMigrated()
        {
            var input = AddLegacy<Vector3Variable>("position");
            input.Value = new Vector3(1f, 2f, 3f);
            var command = AddCommand<TransformProperty>(GetSet.Set, TransformProperty.Property.LocalPosition);
            var moved = new GameObject("Moved");
            _madeObjects.Add(moved);
            GetField<TransformData>(command, "_transformData").Value = moved.transform;
            SetField(command, "_oldInOutVarOfTransform", input);

            MigrateThenRun(command);

            Assert.AreEqual(new Vector3(1f, 2f, 3f), moved.transform.localPosition);
        }

        // As the samples have it
        [Test]
        public void EarlierHyphlowTransformReference_LeavesTheOldFieldEmpty()
        {
            var command = LoadSaved<TransformProperty>(
                "_inOutVar:\n" +
                "  _itemId: 6\n" +
                "  _owningSource: {fileID: 0}\n" +
                "_inOutVarOld: {fileID: 0}");

            Assert.AreEqual(6, GetField<VariableReference>(command, "_inOutVar").ItemId);
            Assert.IsNull(GetField<Variable>(command, "_oldInOutVar"));
        }

        [Test]
        public void EarlierHyphlowAnimatorReference_StillLoads()
        {
            var command = LoadSaved<AnimatorProperty>(
                "_animatorVar:\n" +
                "  _itemId: 4\n" +
                "  _owningSource: {fileID: 0}");

            Assert.AreEqual(4, GetField<VariableReference>(command, "_oldAnimatorRef").ItemId);
        }

        [Test]
        public void EarlierHyphlowAnimatorReference_BecomesTheTarget()
        {
            Muscariable animatorVar = _flowchart.AddNewVariableOfContentType<Animator>("animator",
                _go.AddComponent<Animator>());
            var command = _go.AddComponent<AnimatorProperty>();
            GetField<VariableReference>(command, "_oldAnimatorRef").Variable = animatorVar;

            command.UpgradeLegacyData();

            Assert.AreSame(animatorVar, GetField<AnimatorData>(command, "_animatorData").VarRef);
        }

        [Test]
        public void FungusTypes_CanBeFoundUnderTheirNewNames()
        {
            System.Type[] fromFungus =
            {
                typeof(AnimatorProperty), typeof(AudioSourceProperty), typeof(ColorProperty),
                typeof(GameObjectProperty), typeof(MaterialProperty), typeof(Matrix4x4Property),
                typeof(RigidbodyProperty), typeof(Rigidbody2DProperty), typeof(SpriteProperty),
                typeof(TextureProperty), typeof(TransformProperty), typeof(Vector2Property),
                typeof(Vector3Property), typeof(Vector4Property), typeof(ColliderProperty),
                typeof(Collider2DProperty), typeof(CollisionProperty), typeof(Collision2DProperty),
                typeof(ControllerColliderHitProperty), typeof(QuaternionProperty),
                typeof(Matrix4x4Variable), typeof(Vector4Variable), typeof(QuaternionVariable),
                typeof(CollisionVariable), typeof(Collision2DVariable),
                typeof(ControllerColliderHitVariable), typeof(RigidbodyVariable),
                typeof(Rigidbody2DVariable),
            };

            foreach (System.Type type in fromFungus)
            {
                Assert.IsTrue(System.Attribute.IsDefined(type,
                    typeof(UnityEngine.Scripting.APIUpdating.MovedFromAttribute)),
                    $"{type.Name} has no MovedFrom, so Fungus projects would lose it");
            }
        }

        // As Fungus left them: a key, but no ID
        private T AddLegacy<T>(string key) where T : Variable
        {
            var variable = _go.AddComponent<T>();
            variable.Key = key;
            return variable;
        }

        private T AddCommand<T>(GetSet getOrSet, System.Enum property) where T : BaseVariableProperty
        {
            // Not Flowchart.AddCommand: its Undo steps bring test objects back after the run
            var command = _go.AddComponent<T>();
            command.getOrSet = getOrSet;
            SetField(command, "_property", property);
            return command;
        }

        private const string SavedPrefabPath = "Assets/InOutPropertyTests_Saved.prefab";

        /// <summary>
        /// Loads the command the way Unity loads a saved scene, the only way FormerlySerializedAs
        /// gets applied (JsonUtility ignores it). Its saved fields are replaced with the ones
        /// given, where #0, #1... stand for the other components, in the order given.
        /// </summary>
        private T LoadSaved<T>(string savedFields, params System.Type[] otherComponents)
            where T : Component
        {
            // Unity has to save the prefab first: it rejects file IDs it didn't pick
            var go = new GameObject("Saved");
            go.AddComponent<T>();
            foreach (System.Type other in otherComponents)
            {
                go.AddComponent(other);
            }
            PrefabUtility.SaveAsPrefabAsset(go, SavedPrefabPath);
            UnityObj.DestroyImmediate(go);

            string[] documents = File.ReadAllText(SavedPrefabPath).Split(new[] { "--- !u!" },
                System.StringSplitOptions.None);
            for (int i = 0; i < otherComponents.Length; i++)
            {
                savedFields = savedFields.Replace($"#{i}",
                    FileIdOf(documents, ScriptGuid(otherComponents[i])));
            }

            string commandGuid = ScriptGuid(typeof(T));
            for (int i = 0; i < documents.Length; i++)
            {
                if (documents[i].Contains(commandGuid))
                {
                    documents[i] = WithFields(documents[i], savedFields);
                }
            }

            File.WriteAllText(SavedPrefabPath, string.Join("--- !u!", documents));
            AssetDatabase.ImportAsset(SavedPrefabPath, ImportAssetOptions.ForceUpdate);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SavedPrefabPath);
            Assert.IsNotNull(prefab, "The saved prefab didn't load");
            return prefab.GetComponent<T>();
        }

        // Each document starts with "114 &<fileID>" for a MonoBehaviour
        private static string FileIdOf(string[] documents, string scriptGuid)
        {
            foreach (string document in documents)
            {
                if (document.Contains(scriptGuid))
                {
                    int start = document.IndexOf('&') + 1;
                    int end = document.IndexOfAny(new[] { '\n', '\r', ' ' }, start);
                    return document.Substring(start, end - start);
                }
            }

            throw new System.ArgumentException($"Nothing in the prefab uses script {scriptGuid}");
        }

        // Keeps everything up to the serialized fields, which Unity writes last
        private static string WithFields(string document, string savedFields)
        {
            const string lastBuiltIn = "m_EditorClassIdentifier:";
            int fieldsStart = document.IndexOf('\n', document.IndexOf(lastBuiltIn)) + 1;
            var result = new StringBuilder(document.Substring(0, fieldsStart));
            foreach (string line in savedFields.Split('\n'))
            {
                result.Append("  ").Append(line).Append('\n');
            }
            return result.ToString();
        }

        private static string ScriptGuid(System.Type script)
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:MonoScript {script.Name}"))
            {
                var found = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                if (found != null && found.GetClass() == script)
                {
                    return guid;
                }
            }

            throw new System.ArgumentException($"No script asset holds {script.Name}");
        }

        // Loading queues the link for Hyphration to carry over, which setting it directly doesn't
        private static void LinkAsLoadingWould(VariableData data, string legacyField, Variable legacy)
        {
            SetField(data, legacyField, legacy);
            data.OnAfterDeserialize();
        }

        private Texture2D MakeTexture()
        {
            var texture = new Texture2D(4, 4);
            _madeObjects.Add(texture);
            return texture;
        }

        private void MigrateThenRun(Command command)
        {
            HyphrationMigrators.Migrate(_flowchart, new HyphrationLogEntry());

            CollectionAssert.IsEmpty(_go.GetComponents<Variable>(),
                "Every legacy variable should have been migrated, none left for the command");
            command.OnEnter();
        }

        private object ValueOf(string key)
        {
            IVariable variable = _flowchart.GetVariable(key);
            Assert.IsNotNull(variable, $"No variable '{key}' after migrating");
            return variable.BoxedValue;
        }

        private double NumberIn(string key)
        {
            return System.Convert.ToDouble(ValueOf(key));
        }

        // The Vector variable that Vector3 ones migrate to holds a Vector4
        private static Vector3 AsVector3(object value)
        {
            return value is Vector4 vector4 ?
                (Vector3)vector4 :
                (Vector3)value;
        }

        private static T GetField<T>(object target, string fieldName)
        {
            return (T)FindField(target.GetType(), fieldName).GetValue(target);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FindField(target.GetType(), fieldName).SetValue(target, value);
        }

        // Walks up the hierarchy, since the old in/out field lives in the base class
        private static FieldInfo FindField(System.Type type, string fieldName)
        {
            for (System.Type current = type; current != null; current = current.BaseType)
            {
                FieldInfo field = current.GetField(fieldName,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null)
                {
                    return field;
                }
            }

            throw new System.ArgumentException($"{type.Name} has no field '{fieldName}'");
        }
    }
}
