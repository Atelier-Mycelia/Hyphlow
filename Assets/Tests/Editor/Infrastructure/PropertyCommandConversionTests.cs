using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.MyceliariumInt;
using NUnit.Framework;
using UnityEngine;
using GetSet = AtMycelia.Hyphlow.BaseVariableProperty.GetSet;
using UnityObj = UnityEngine.Object;
using Legacy = AtMycelia.Hyphlow.Legacy;

namespace VScriptingTests.Infrastructure
{
    /// <summary>
    /// Covers turning the legacy Property Commands into Hyphommands.
    /// </summary>
    public class PropertyCommandConversionTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        private GameObject _go;
        private Flowchart _flowchart;
        private int _variableCount;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("PropertyCommandConversionTests");
            _flowchart = _go.AddComponent<Flowchart>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
        }

        [Test]
        public void EveryPropertyCommand_KeepsItsSettingsAndLinks()
        {
            AssertCarriesOver<Legacy.AnimatorProperty, AnimatorProperty, Animator>();
            AssertCarriesOver<Legacy.AudioClipProperty, AudioClipProperty, AudioClip>();
            AssertCarriesOver<Legacy.AudioSourceProperty, AudioSourceProperty, AudioSource>();
            AssertCarriesOver<Legacy.Collider2DProperty, Collider2DProperty, Collider2D>();
            AssertCarriesOver<Legacy.ColliderProperty, ColliderProperty, Collider>();
            AssertCarriesOver<Legacy.Collision2DProperty, Collision2DProperty, Collision2D>();
            AssertCarriesOver<Legacy.CollisionProperty, CollisionProperty, UnityEngine.Collision>();
            AssertCarriesOver<Legacy.ColorProperty, ColorProperty, Color>();
            AssertCarriesOver<Legacy.ControllerColliderHitProperty, ControllerColliderHitProperty,
                ControllerColliderHit>();
            AssertCarriesOver<Legacy.GameObjectProperty, GameObjectProperty, GameObject>();
            AssertCarriesOver<Legacy.MaterialProperty, MaterialProperty, Material>();
            AssertCarriesOver<Legacy.Matrix4x4Property, Matrix4x4Property, Matrix4x4>();
            AssertCarriesOver<Legacy.QuaternionProperty, QuaternionProperty, Quaternion>();
            AssertCarriesOver<Legacy.SpriteProperty, SpriteProperty, Sprite>();
            AssertCarriesOver<Legacy.TextureProperty, TextureProperty, Texture>();
            AssertCarriesOver<Legacy.Vector2Property, Vector2Property, Vector2>();
            AssertCarriesOver<Legacy.Vector3Property, Vector3Property, Vector3>();
            AssertCarriesOver<Legacy.Vector4Property, Vector4Property, Vector4>();
            AssertCarriesOver<Legacy.RigidbodyProperty, RigidbodyProperty, Rigidbody>();
            AssertCarriesOver<Legacy.Rigidbody2DProperty, Rigidbody2DProperty, Rigidbody2D>();
            AssertCarriesOver<Legacy.PhysicsBodyProperty, PhysicsBodyProperty, Rigidbody>();
        }

        // Gives the legacy Command non-default settings, then compares it with what it became
        private void AssertCarriesOver<TLegacy, TNew, TTarget>()
            where TLegacy : BaseVariableProperty
            where TNew : Hyphommand
        {
            string name = typeof(TNew).Name;
            Block block = MakeBlock();
            var legacy = _go.AddComponent<TLegacy>();
            block.Add(legacy, triggerSignals: false);

            legacy.getOrSet = GetSet.Set;
            FieldInfo property = typeof(TLegacy).GetField("_property", Private);
            System.Array values = System.Enum.GetValues(property.FieldType);
            property.SetValue(legacy, values.GetValue(values.Length - 1));

            // The legacy Rigidbody ones count an empty target variable as an error
            Muscariable target = AddVariable(MakeBody<TTarget>());
            VariableData data = DataFor<TTarget>(legacy);
            data.VarRef = target;
            Muscariable inOut = AddVariable<float>(0f);
            InOutOf(legacy).Variable = inOut;
            string before = legacy.GetSummary();

            LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);

            Assert.IsInstanceOf<TNew>(block.CommandList[0], name);
            var converted = (TNew)block.CommandList[0];
            Assert.AreEqual(before, converted.GetSummary(), name);
            Assert.AreSame(target, DataFor<TTarget>(converted).VarRef, name);
            Assert.AreSame(inOut, InOutOf(converted).Variable, name);
            Assert.AreEqual((int)values.GetValue(values.Length - 1),
                System.Convert.ToInt32(typeof(TNew).GetField("_property", Private).GetValue(converted)),
                name);
        }

        // A body for the types that are one, nothing for the rest
        private TTarget MakeBody<TTarget>()
        {
            bool isBody = typeof(TTarget) == typeof(Rigidbody) ||
                typeof(TTarget) == typeof(Rigidbody2D);
            if (!isBody)
            {
                return default;
            }

            // One GameObject can't hold both kinds of body
            var holder = new GameObject("Body");
            holder.transform.SetParent(_go.transform);
            return (TTarget)(object)holder.AddComponent(typeof(TTarget));
        }

        private Block MakeBlock()
        {
            var block = _flowchart.CreateBlock(Vector2.zero) as Block;
            block.BlockName = $"Block{_variableCount++}";
            return block;
        }

        private Muscariable AddVariable<T>(T value)
        {
            string key = $"variable{_variableCount++}";
            Muscariable variable = _flowchart.AddNewVariableOfContentType<T>(key, value);
            variable.Key = key;
            return variable;
        }

        private static VariableData DataFor<TTarget>(object command)
        {
            for (System.Type type = command.GetType(); type != null; type = type.BaseType)
            {
                foreach (FieldInfo field in type.GetFields(Private | BindingFlags.DeclaredOnly))
                {
                    if (field.GetValue(command) is VariableData data &&
                        data.ContentType == typeof(TTarget))
                    {
                        return data;
                    }
                }
            }

            Assert.Fail($"{command.GetType().Name} has no {typeof(TTarget).Name} data");
            return null;
        }

        private static VariableReference InOutOf(object command)
        {
            PropertyInfo inOut = command.GetType().GetProperty("InOutRef", Private);
            if (inOut != null)
            {
                return (VariableReference)inOut.GetValue(command);
            }

            // The legacy Rigidbody ones have no such property
            return (VariableReference)command.GetType().GetField("_inOutVar", Private)
                .GetValue(command);
        }

        [Test]
        public void PhysicsBody_KeepsItsTwoDimensionalSettings()
        {
            Block block = MakeBlock();
            var legacy = _go.AddComponent<Legacy.PhysicsBodyProperty>();
            block.Add(legacy, triggerSignals: false);
            SetPrivate(legacy, "_dimension", Legacy.PhysicsBodyProperty.Dimension.TwoD);
            SetPrivate(legacy, "_property2D", Legacy.Rigidbody2DProperty.Property.GravityScale);
            Muscariable target = AddVariable(MakeBody<Rigidbody2D>());
            DataFor<Rigidbody2D>(legacy).VarRef = target;
            InOutOf(legacy).Variable = AddVariable<float>(0f);
            string before = legacy.GetSummary();

            LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);

            var converted = (PhysicsBodyProperty)block.CommandList[0];
            Assert.AreEqual(before, converted.GetSummary());
            StringAssert.Contains("GravityScale", before);
            Assert.AreSame(target, DataFor<Rigidbody2D>(converted).VarRef);
        }

        // A Collision event handler, say, only fills its variable during play
        [Test]
        public void RigidbodySummary_AllowsAnEmptyTargetVariable()
        {
            var command = new RigidbodyProperty();
            MakeBlock().Add(command, triggerSignals: false);
            DataFor<Rigidbody>(command).VarRef = AddVariable<Rigidbody>(null);
            InOutOf(command).Variable = AddVariable(Vector3.zero);

            StringAssert.DoesNotStartWith("Error", command.GetSummary());
        }

        [Test]
        public void Hyphration_CarriesFungusVariablesIntoTheNewCommand()
        {
            Block block = MakeBlock();
            var target = _go.AddComponent<ColorVariable>();
            target.Key = "tint";
            target.Value = Color.white;
            var input = _go.AddComponent<FloatVariable>();
            input.Key = "alpha";
            input.Value = 0.5f;
            var legacy = _go.AddComponent<Legacy.ColorProperty>();
            block.Add(legacy, triggerSignals: false);
            legacy.getOrSet = GetSet.Set;
            SetPrivate(legacy, "_property", Legacy.ColorProperty.Property.A);
            SetPrivate(legacy, "_oldColorVar", target);
            SetPrivate(legacy, "_oldInOutVar", input);

            HyphrationMigrators.Migrate(_flowchart, new HyphrationLogEntry());

            CollectionAssert.IsEmpty(_go.GetComponents<Variable>());
            var converted = (ColorProperty)block.CommandList[0];
            converted.OnEnter();
            Assert.AreEqual(new Color(1f, 1f, 1f, 0.5f),
                (Color)_flowchart.GetVariable("tint").BoxedValue);
        }

        private static void SetPrivate(object target, string field, object value)
        {
            for (System.Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo info = type.GetField(field, Private | BindingFlags.DeclaredOnly);
                if (info != null)
                {
                    info.SetValue(target, value);
                    return;
                }
            }

            Assert.Fail($"No field {field} on {target.GetType().Name}");
        }
    }
}
