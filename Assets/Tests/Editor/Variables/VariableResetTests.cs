using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.MyceliariumInt;
using NUnit.Framework;
using UnityEngine;

namespace VScriptingTests.VariableOperations
{
	/// <summary>
	/// Resetting a Flowchart should put its variables back to what they started with.
	/// </summary>
	public class VariableResetTests
	{
		private GameObject _holder;
		private Flowchart _flowchart;

		[SetUp]
		public void SetUp()
		{
			_holder = new GameObject("VariableResetTests");
			_flowchart = _holder.AddComponent<Flowchart>();
		}

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(_holder);
		}

		[Test]
		public void Reset_GoesBackToTheValueHeldWhenTheFlowchartWasEnabled()
		{
			Muscariable variable = _flowchart.AddNewVariableOfContentType<string>("name", "Ann");
			variable.BoxedValue = "Bob"; // Edited after being added, as in the variable list

			_holder.SetActive(false);
			_holder.SetActive(true); // Where the manager records start values
			variable.BoxedValue = "Cat";
			_flowchart.ResetFlowchart(resetCommands: false, resetVariables: true);

			Assert.AreEqual("Bob", variable.BoxedValue);
		}

		[Test]
		public void Reset_RestoresAComponentReference()
		{
			var body = _holder.AddComponent<Rigidbody>();
			Muscariable variable = _flowchart.AddNewVariableOfContentType<Rigidbody>("body", body);
			Assert.AreSame(body, ((IVariable<Rigidbody>)variable).Value);

			variable.BoxedValue = null;
			_flowchart.ResetFlowchart(resetCommands: false, resetVariables: true);

			Assert.AreSame(body, ((IVariable<Rigidbody>)variable).Value);
		}

		[Test]
		public void AddingAVariableWithADefaultValue_UsesTheGivenKey()
		{
			_flowchart.AddNewVariableOfContentType<string>("name", "Ann");

			Assert.IsNotNull(_flowchart.GetVariable("name"));
		}

		[Test]
		public void Reset_AfterMigration_GoesBackToTheLegacyVariablesValue()
		{
			var legacy = _holder.AddComponent<StringVariable>();
			legacy.Key = "name";
			legacy.Value = "Bob";

			new LegacyVariableMigrator().Migrate(_flowchart, new HyphrationLogEntry());
			IVariable migrated = _flowchart.GetVariable("name");
			migrated.BoxedValue = "Cat";
			_flowchart.ResetFlowchart(resetCommands: false, resetVariables: true);

			Assert.AreEqual("Bob", migrated.BoxedValue);
		}
	}
}
