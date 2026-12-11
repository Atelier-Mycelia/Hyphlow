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
