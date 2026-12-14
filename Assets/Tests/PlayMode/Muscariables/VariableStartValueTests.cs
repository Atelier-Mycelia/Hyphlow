using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;

namespace AtMycelia.Hyphlow.PlayModeTests
{
	public class VariableStartValueTests
	{
		private GameObject _original;
		private GameObject _loaded;

		[TearDown]
		public void TearDown()
		{
			Object.DestroyImmediate(_loaded);
			Object.DestroyImmediate(_original);
		}

		[Test]
		public void ReenablingAFlowchart_DoesNotChangeWhatResetGoesBackTo()
		{
			_original = new GameObject("VariableStartValueTests");
			_original.AddComponent<Flowchart>().AddNewVariableOfContentType<string>("name", "Ann");
			// A copy comes up with its variables already there, like one loaded with a scene
			_loaded = Object.Instantiate(_original);
			var flowchart = _loaded.GetComponent<Flowchart>();
			flowchart.GetVariable("name").BoxedValue = "Bob";

			_loaded.SetActive(false);
			_loaded.SetActive(true);
			flowchart.ResetFlowchart(resetCommands: false, resetVariables: true);

			Assert.AreEqual("Ann", flowchart.GetVariable("name").BoxedValue);
		}

		// The editor no longer records start values, so a value edited there is only made
		// the start value once the Flowchart is enabled in Play Mode
		[Test]
		public void AValueEditedBeforePlay_IsWhatResetGoesBackTo()
		{
			_original = new GameObject("VariableStartValueTests");
			_original.AddComponent<Flowchart>().AddNewVariableOfContentType<string>("name", "Ann");
			_original.GetComponent<Flowchart>().GetVariable("name").BoxedValue = "Bob";
			// Copied while inactive, so the copy holds the edited value without having
			// recorded it, like one loaded with a scene
			_original.SetActive(false);
			_loaded = Object.Instantiate(_original);
			var flowchart = _loaded.GetComponent<Flowchart>();

			_loaded.SetActive(true);
			flowchart.GetVariable("name").BoxedValue = "Cat";
			flowchart.ResetFlowchart(resetCommands: false, resetVariables: true);

			Assert.AreEqual("Bob", flowchart.GetVariable("name").BoxedValue);
		}

		[Test]
		public void AVariableAddedMidGame_KeepsTheStartValueItJoinedWith()
		{
			_original = new GameObject("VariableStartValueTests");
			var flowchart = _original.AddComponent<Flowchart>();
			flowchart.AddNewVariableOfContentType<string>("name", "Ann");
			flowchart.GetVariable("name").BoxedValue = "Bob";

			_original.SetActive(false);
			_original.SetActive(true);
			flowchart.ResetFlowchart(resetCommands: false, resetVariables: true);

			Assert.AreEqual("Ann", flowchart.GetVariable("name").BoxedValue);
		}
	}
}
