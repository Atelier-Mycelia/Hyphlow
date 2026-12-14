using System.Collections.Generic;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using AtMycelia.Hyphlow.MyceliariumInt;
using NUnit.Framework;
using UnityEngine;

namespace VScriptingTests.VariableOperations
{
    public class VectorMigrationTests
    {
        private VariableSet _set;

        [SetUp]
        public void SetUp()
        {
            _set = ScriptableObject.CreateInstance<VariableSet>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_set);
        }

        [Test]
        public void MigrateSet_ConvertsVectorTwo_KeepingIdentityAndValue()
        {
            var old = new VectorTwoMuscariable { Key = "pos", ItemId = 7, Value = new Vector2(1, 2) };
            _set.AddVariable(old);

            var entry = new HyphrationLogEntry();
            HyphrationMigrators.Migrate(_set, entry);
            List<HyphrationMigration> migrations = entry.Migrations;

            Assert.AreEqual(1, entry.MigratedCount);
            var result = _set.Variables[_set.Variables.Count - 1] as VectorMuscariable;
            Assert.IsNotNull(result);
            Assert.AreEqual("pos", result.Key);
            Assert.AreEqual(7, result.ItemId);
            Assert.AreEqual(new Vector4(1, 2, 0, 0), result.Value);
            Assert.AreEqual(VectorDimension.TwoD, result.Dimension);
            Assert.AreEqual(nameof(VectorTwoMuscariable), migrations[0].FromType);
            Assert.AreEqual(nameof(VectorMuscariable), migrations[0].ToType);
        }

        [Test]
        public void MigrateSet_ConvertsVectorThreeAndFour_WithMatchingDimensions()
        {
            _set.AddVariable(new VectorThreeMuscariable { Key = "three", Value = new Vector3(1, 2, 3) });
            _set.AddVariable(new VectorFourMuscariable { Key = "four", Value = new Vector4(1, 2, 3, 4) });

            Assert.AreEqual(2, HyphrationMigrators.CountMigratable(_set));
            var entry = new HyphrationLogEntry();
            HyphrationMigrators.Migrate(_set, entry);
            Assert.AreEqual(2, entry.MigratedCount);
            Assert.AreEqual(0, HyphrationMigrators.CountMigratable(_set));

            VectorMuscariable three = null, four = null;
            foreach (IVariable variable in _set.Variables)
            {
                if (variable.Key == "three") three = variable as VectorMuscariable;
                if (variable.Key == "four") four = variable as VectorMuscariable;
            }

            Assert.AreEqual(VectorDimension.ThreeD, three.Dimension);
            Assert.AreEqual(new Vector4(1, 2, 3, 0), three.Value);
            Assert.AreEqual(VectorDimension.FourD, four.Dimension);
            Assert.AreEqual(new Vector4(1, 2, 3, 4), four.Value);
        }

        [Test]
        public void MigrateSet_KeepsConvertedVariablesInTheirOriginalPositions()
        {
            _set.AddVariable(new VectorTwoMuscariable { Key = "first", Value = new Vector2(1, 2) });
            _set.AddVariable(new StringMuscariable { Key = "middle" });
            _set.AddVariable(new VectorThreeMuscariable { Key = "last", Value = new Vector3(1, 2, 3) });

            HyphrationMigrators.Migrate(_set, new HyphrationLogEntry());

            Assert.AreEqual("first", _set.Variables[0].Key);
            Assert.IsInstanceOf<VectorMuscariable>(_set.Variables[0]);
            Assert.AreEqual("middle", _set.Variables[1].Key);
            Assert.AreEqual("last", _set.Variables[2].Key);
            Assert.IsInstanceOf<VectorMuscariable>(_set.Variables[2]);
        }
    }
}
