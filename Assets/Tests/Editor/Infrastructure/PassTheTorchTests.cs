using System;
using System.Collections.Generic;
using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.RuntimeTesting;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.Infrastructure
{
    /// <summary>
    /// Covers legacy Commands making their own Hyphommand successor, which is how Hyphration
    /// converts the ones that carry <see cref="PassesTorchToAttribute"/>.
    /// </summary>
    public class PassTheTorchTests
    {
        private GameObject _go;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("PassTheTorchTests");
            _flowchart = _go.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_go);
        }

        private static IEnumerable<Type> TypesThatPassTheTorch()
        {
            foreach (Type type in TypeCache.GetTypesWithAttribute<PassesTorchToAttribute>())
            {
                // The handlers that do are covered by LegacyHandlerConverterTests
                if (typeof(Command).IsAssignableFrom(type))
                {
                    yield return type;
                }
            }
        }

        [Test]
        public void ThereAreCommandsThatPassTheTorch()
        {
            Assert.IsNotEmpty(new List<Type>(TypesThatPassTheTorch()));
        }

        [Test]
        public void EveryOne_MakesItsSuccessor_KeepingTheSharedSettings()
        {
            foreach (Type type in TypesThatPassTheTorch())
            {
                var legacy = (Command)_go.AddComponent(type);
                legacy.ItemId = 7;
                legacy.IndentLevel = 2;
                legacy.Enabled = false;
                Type expected = type.GetCustomAttribute<PassesTorchToAttribute>(false).Successor;

                Assert.IsTrue(legacy.HasTorchToPass, type.Name);
                Hyphommand successor = legacy.PassTheTorch();

                Assert.AreEqual(expected, successor.GetType(), type.Name);
                Assert.AreEqual(7, successor.ItemId, type.Name);
                Assert.AreEqual(2, successor.IndentLevel, type.Name);
                Assert.IsFalse(successor.Enabled, type.Name);
            }
        }

        [Test]
        public void ASubclassOfOne_HasNoTorchToPass_AndIsLeftAlone()
        {
            var custom = _go.AddComponent<CustomLegacyAbs>();
            _block.Add(custom, triggerSignals: false);

            int converted = LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);

            Assert.IsFalse(custom.HasTorchToPass);
            Assert.AreEqual(0, converted);
            Assert.IsTrue(custom != null, "Its component shouldn't have been destroyed");
            Assert.IsInstanceOf<CustomLegacyAbs>(_block.CommandList[0]);
            Assert.Throws<InvalidOperationException>(() => custom.PassTheTorch());
        }

        [Test]
        public void ACommandThatPassesTheTorch_IsConvertedByTheConverter()
        {
            var abs = _go.AddComponent<AtMycelia.Hyphlow.Legacy.Abs>();
            _block.Add(abs, triggerSignals: false);
            byte id = abs.ItemId;

            int converted = LegacyCommandConverter.MigrateFlowchart(_flowchart, recordUndo: false);

            Assert.AreEqual(1, converted);
            Assert.IsInstanceOf<Abs>(_block.CommandList[0]);
            Assert.AreEqual(id, _block.CommandList[0].ItemId);
            Assert.IsTrue(abs == null, "The legacy component should be gone");
        }
    }
}
