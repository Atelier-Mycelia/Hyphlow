using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using AtMycelia.Hyphlow;
using UnityObject = UnityEngine.Object;

namespace VScriptingTests.Variables
{
    /// <summary>
    /// A variable's Owner isn't serialized, so after a load it has to be filled in again.
    /// A reference to a variable that's saved without an owner can't be looked up later.
    /// </summary>
    public sealed class VariableOwnershipTests
    {
        private GameObject _flowchartObject;
        private Flowchart _flowchart;
        private VariableManagerComponent _varManager;
        private Muscariable<Vector3> _variable;

        [SetUp]
        public void SetUp()
        {
            // Hidden and unsaved, so the scene the user has open stays untouched
            _flowchartObject = new GameObject("OwnershipTestFlowchart");
            _flowchartObject.hideFlags = HideFlags.HideAndDontSave;

            _flowchart = _flowchartObject.AddComponent<Flowchart>();
            _varManager = _flowchartObject.GetComponent<VariableManagerComponent>();
            Assert.IsNotNull(_varManager, "VariableManagerComponent not found on Flowchart.");

            _variable = _varManager.AddNewVariableOfContentType<Vector3>("onScreenPos", Vector3.zero);
            Assert.IsNotNull(_variable, "Failed to add the variable.");
        }

        [TearDown]
        public void TearDown()
        {
            if (_flowchartObject != null)
            {
                UnityObject.DestroyImmediate(_flowchartObject);
            }
        }

        [Test]
        public void NewlyAddedVariable_IsOwnedByTheFlowchart()
        {
            Assert.AreSame(_flowchart, _variable.Owner);
        }

        [Test]
        public void Refresh_AfterTheInnerManagerLostItsOwner_StillGivesVariablesTheFlowchart()
        {
            ForgetOwnersTheWayALoadDoes();

            _varManager.Refresh();

            Assert.AreSame(_flowchart, _variable.Owner,
                "Refresh stamped something other than the Flowchart on the variable.");
        }

        [Test]
        public void RebuildingTheRegistry_FixesFlowchartVariablesThatLackedAnOwner()
        {
            _variable.Owner = null;

            VariableRegistry.Rebuild(_flowchart);

            Assert.AreSame(_flowchart, _variable.Owner);
        }

        private void ForgetOwnersTheWayALoadDoes()
        {
            var innerManagerField = typeof(VariableManagerComponent).GetField("_variableManager",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(innerManagerField, "Could not find _variableManager via reflection.");
            object innerManager = innerManagerField.GetValue(_varManager);

            var ownerField = typeof(VariableManager).GetField("_varOwner",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(ownerField, "Could not find _varOwner via reflection.");

            // Neither is serialized, so both are empty on a freshly loaded variable manager
            ownerField.SetValue(innerManager, null);
            _variable.Owner = null;
        }
    }
}
