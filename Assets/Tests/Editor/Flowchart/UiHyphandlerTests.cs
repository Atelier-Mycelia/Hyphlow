using System;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers the UI Hyphandlers. Their events are invoked directly, and ExecuteBlock is only
    /// counted, so that nothing here depends on play mode.
    /// </summary>
    public class UiHyphandlerTests
    {
        private GameObject _fcHolder, _uiHolder, _otherUiHolder;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("UiHyphandlerTests_Flowchart");
            _flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";

            _uiHolder = new GameObject("UiHyphandlerTests_Ui");
            _otherUiHolder = new GameObject("UiHyphandlerTests_OtherUi");
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
            UnityObj.DestroyImmediate(_uiHolder);
            UnityObj.DestroyImmediate(_otherUiHolder);
        }

        private static THandler Targeting<THandler>(THandler handler, GameObject target)
            where THandler : SingleTargetUiHyphandler
        {
            handler.Target.SetFor(typeof(GameObject));
            handler.Target.BoxedValue = target;
            return handler;
        }

        #region Targets

        [Test]
        public void Target_CanBeATransform()
        {
            var slider = _uiHolder.AddComponent<Slider>();
            var handler = new TestSliderChanged();
            handler.Target.SetFor(typeof(Transform));
            handler.Target.BoxedValue = _uiHolder.transform;
            _block.EventHandler = handler;

            slider.onValueChanged.Invoke(0.5f);

            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void Target_CanBeAnotherComponentOnTheSameObject()
        {
            var slider = _uiHolder.AddComponent<Slider>();
            var handler = new TestSliderChanged();
            handler.Target.SetFor(typeof(Component));
            handler.Target.BoxedValue = _uiHolder.GetComponent<RectTransform>();
            _block.EventHandler = handler;

            slider.onValueChanged.Invoke(0.5f);

            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void Target_CanComeFromAVariable()
        {
            var slider = _uiHolder.AddComponent<Slider>();
            var variable = _flowchart.AddNewVariableOfContentType<GameObject>("ui", _uiHolder);
            variable.Key = "ui";
            var handler = new TestSliderChanged();
            handler.Target.VarRef = variable;
            _block.EventHandler = handler;

            slider.onValueChanged.Invoke(0.5f);

            Assert.AreEqual(1, handler.Executions);
            Assert.AreEqual("ui", handler.GetSummary());
        }

        // Duplicating objects and copy/pasting Blocks serialize in different ways, and the
        // nested target data has to survive both
        [TestCase(typeof(GameObject))]
        [TestCase(typeof(Transform))]
        [TestCase(typeof(Component))]
        public void Target_SurvivesSerialization(Type contentType)
        {
            UnityObj targetObject = contentType == typeof(GameObject) ?
                (UnityObj)_uiHolder :
                _uiHolder.transform;
            var handler = new TestSliderChanged();
            handler.Target.SetFor(contentType);
            handler.Target.BoxedValue = targetObject;
            _block.EventHandler = handler;

            var copied = (TestSliderChanged)BlockClipboardEntry.HyphandlerCopier.DeepCopy(handler);
            Assert.AreNotSame(handler, copied);
            Assert.AreNotSame(handler.Target, copied.Target);
            Assert.IsTrue(targetObject == copied.Target.BoxedValue as UnityObj, "Copy/paste");

            GameObject cloneHolder = UnityObj.Instantiate(_fcHolder);
            try
            {
                var clone = (TestSliderChanged)cloneHolder.GetComponent<Block>().EventHandler;
                Assert.AreSame(targetObject, clone.Target.BoxedValue, "Duplication");
            }
            finally
            {
                UnityObj.DestroyImmediate(cloneHolder);
            }
        }

        #endregion

        #region TextMeshPro

        [Test]
        public void EndEdit_WorksWithTmpInputField()
        {
            var field = _uiHolder.AddComponent<TMP_InputField>();
            var handler = Targeting(new TestEndEdit(), _uiHolder);
            _block.EventHandler = handler;

            field.onEndEdit.Invoke("a");
            _block.enabled = false;
            field.onEndEdit.Invoke("b");

            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void TextChanged_WorksWithTmpInputField()
        {
            var field = _uiHolder.AddComponent<TMP_InputField>();
            var output = _flowchart.AddNewVariableOfContentType<string>("typed", "");
            var handler = Targeting(new TestTextChanged(), _uiHolder);
            handler.Output.Variable = output;
            _block.EventHandler = handler;

            field.onValueChanged.Invoke("hello");

            Assert.AreEqual(1, handler.Executions);
            Assert.AreEqual("hello", output.BoxedValue);
        }

        #endregion

        #region End Edit

        [Test]
        public void EndEdit_ExecutesOnlyWhileBlockIsEnabled()
        {
            var field = _uiHolder.AddComponent<InputField>();
            var handler = Targeting(new TestEndEdit(), _uiHolder);
            _block.EventHandler = handler;

            field.onEndEdit.Invoke("a");
            Assert.AreEqual(1, handler.Executions);

            _block.enabled = false;
            field.onEndEdit.Invoke("b");
            Assert.AreEqual(1, handler.Executions);

            _block.enabled = true;
            field.onEndEdit.Invoke("c");
            Assert.AreEqual(2, handler.Executions, "Re-enabling must subscribe exactly once.");
        }

        [Test]
        public void EndEdit_ChangingTarget_MovesTheSubscription()
        {
            var first = _uiHolder.AddComponent<InputField>();
            var second = _otherUiHolder.AddComponent<InputField>();
            var handler = Targeting(new TestEndEdit(), _uiHolder);
            _block.EventHandler = handler;

            handler.Target.BoxedValue = _otherUiHolder;
            handler.RefreshSubscription();
            first.onEndEdit.Invoke("a");
            Assert.AreEqual(0, handler.Executions);

            second.onEndEdit.Invoke("b");
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void EndEdit_ClearingTargetThenDisabling_Unsubscribes()
        {
            var field = _uiHolder.AddComponent<InputField>();
            var handler = Targeting(new TestEndEdit(), _uiHolder);
            _block.EventHandler = handler;

            handler.Target.BoxedValue = null;
            _block.enabled = false;
            field.onEndEdit.Invoke("a");

            Assert.AreEqual(0, handler.Executions);
        }

        [Test]
        public void EndEdit_WithoutTarget_CanStillBeEnabledAndDisabled()
        {
            var handler = new TestEndEdit();

            _block.EventHandler = handler;

            Assert.DoesNotThrow(() => _block.enabled = false);
        }

        #endregion

        #region Input Field Text Changed

        [Test]
        public void TextChanged_WritesOutputBeforeExecuting()
        {
            var field = _uiHolder.AddComponent<InputField>();
            var output = _flowchart.AddNewVariableOfContentType<string>("typed", "");
            var handler = Targeting(new TestTextChanged(), _uiHolder);
            handler.Output.Variable = output;
            handler.OnExecute = () => Assert.AreEqual("hello", output.BoxedValue);
            _block.EventHandler = handler;

            field.onValueChanged.Invoke("hello");

            Assert.AreEqual(1, handler.Executions);
            Assert.AreEqual("hello", output.BoxedValue);
        }

        [Test]
        public void TextChanged_WithoutOutput_StillExecutes()
        {
            var field = _uiHolder.AddComponent<InputField>();
            var handler = Targeting(new TestTextChanged(), _uiHolder);
            _block.EventHandler = handler;

            field.onValueChanged.Invoke("hello");

            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void TextChanged_RemovingHandler_Unsubscribes()
        {
            var field = _uiHolder.AddComponent<InputField>();
            var handler = Targeting(new TestTextChanged(), _uiHolder);
            _block.EventHandler = handler;

            _block.EventHandler = null;
            field.onValueChanged.Invoke("hello");

            Assert.AreEqual(0, handler.Executions);
        }

        #endregion

        #region Slider Changed

        [Test]
        public void SliderChanged_WritesOutputAndExecutes()
        {
            var slider = _uiHolder.AddComponent<Slider>();
            var output = _flowchart.AddNewVariableOfContentType<float>("sliderValue", 0f);
            var handler = Targeting(new TestSliderChanged(), _uiHolder);
            handler.Output.Variable = output;
            _block.EventHandler = handler;

            slider.onValueChanged.Invoke(0.25f);

            Assert.AreEqual(1, handler.Executions);
            Assert.AreEqual(0.25f, (float)output.BoxedValue);
        }

        [Test]
        public void SliderChanged_WithoutOutput_StillExecutes()
        {
            var slider = _uiHolder.AddComponent<Slider>();
            var handler = Targeting(new TestSliderChanged(), _uiHolder);
            _block.EventHandler = handler;

            slider.onValueChanged.Invoke(0.5f);

            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void SliderChanged_DisabledBlock_Unsubscribes()
        {
            var slider = _uiHolder.AddComponent<Slider>();
            var handler = Targeting(new TestSliderChanged(), _uiHolder);
            _block.EventHandler = handler;

            _block.enabled = false;
            slider.onValueChanged.Invoke(0.5f);

            Assert.AreEqual(0, handler.Executions);
        }

        #endregion

        #region Button Clicked

        private static AnyVariableData TargetData(GameObject target)
        {
            var data = new AnyVariableData();
            data.SetFor(typeof(GameObject));
            data.BoxedValue = target;
            return data;
        }

        private static Button AddButton(GameObject parent)
        {
            var holder = new GameObject("Button");
            holder.transform.SetParent(parent.transform);
            return holder.AddComponent<Button>();
        }

        private TestButtonClicked HostButtonHandler(params GameObject[] targets)
        {
            var handler = new TestButtonClicked();
            foreach (GameObject target in targets)
            {
                handler.Targets.Add(TargetData(target));
            }

            _block.EventHandler = handler;
            return handler;
        }

        [Test]
        public void ButtonClicked_RespondsToButtonsOnAndUnderEveryTarget()
        {
            var onTarget = _uiHolder.AddComponent<Button>();
            var child = AddButton(_uiHolder);
            var inactive = AddButton(_otherUiHolder);
            inactive.gameObject.SetActive(false);
            var handler = HostButtonHandler(_uiHolder, _otherUiHolder);

            onTarget.onClick.Invoke();
            child.onClick.Invoke();
            inactive.onClick.Invoke();

            Assert.AreEqual(3, handler.Executions);
        }

        [Test]
        public void ButtonClicked_OverlappingTargets_ExecuteOncePerClick()
        {
            var button = AddButton(_uiHolder);
            var handler = HostButtonHandler(_uiHolder, button.gameObject);

            button.onClick.Invoke();

            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void ButtonClicked_LaterGathering_PicksUpNewButtonsWithoutDoubling()
        {
            var early = AddButton(_uiHolder);
            var handler = HostButtonHandler(_uiHolder);
            var late = AddButton(_uiHolder);

            handler.GatherAgain();
            early.onClick.Invoke();
            late.onClick.Invoke();

            Assert.AreEqual(2, handler.Executions);
        }

        [Test]
        public void ButtonClicked_DisabledBlock_Unsubscribes()
        {
            var button = AddButton(_uiHolder);
            var handler = HostButtonHandler(_uiHolder);

            _block.enabled = false;
            button.onClick.Invoke();

            Assert.AreEqual(0, handler.Executions);
        }

        [Test]
        public void ButtonClicked_TargetsSurviveSerialization()
        {
            HostButtonHandler(_uiHolder, _otherUiHolder);

            GameObject cloneHolder = UnityObj.Instantiate(_fcHolder);
            try
            {
                var clone = (TestButtonClicked)cloneHolder.GetComponent<Block>().EventHandler;
                Assert.AreEqual(2, clone.Targets.Count);
                Assert.AreSame(_uiHolder, clone.Targets[0].BoxedValue);
                Assert.AreSame(_otherUiHolder, clone.Targets[1].BoxedValue);
            }
            finally
            {
                UnityObj.DestroyImmediate(cloneHolder);
            }
        }

        // What adding a list entry in the inspector leaves behind
        [Test]
        public void ButtonClicked_Validate_SeparatesEntriesSharingData()
        {
            var handler = new TestButtonClicked();
            handler.Targets.Add(TargetData(_uiHolder));
            handler.Targets.Add(handler.Targets[0]);

            handler.Validate();

            Assert.AreSame(_uiHolder, handler.Targets[0].BoxedValue);
            Assert.AreNotSame(handler.Targets[0], handler.Targets[1]);
            Assert.IsNull(handler.Targets[1].BoxedValue);
        }

        #endregion

        #region Toggle Changed

        [Test]
        public void ToggleChanged_WritesOutputAndExecutes()
        {
            var toggle = _uiHolder.AddComponent<Toggle>();
            var output = _flowchart.AddNewVariableOfContentType<bool>("toggleState", false);
            var handler = Targeting(new TestToggleChanged(), _uiHolder);
            handler.Output.Variable = output;
            _block.EventHandler = handler;

            toggle.onValueChanged.Invoke(true);

            Assert.AreEqual(1, handler.Executions);
            Assert.AreEqual(true, output.BoxedValue);
        }

        [Test]
        public void ToggleChanged_DisabledBlock_Unsubscribes()
        {
            var toggle = _uiHolder.AddComponent<Toggle>();
            var handler = Targeting(new TestToggleChanged(), _uiHolder);
            _block.EventHandler = handler;

            _block.enabled = false;
            toggle.onValueChanged.Invoke(true);

            Assert.AreEqual(0, handler.Executions);
        }

        #endregion
    }

    [EventHandlerInfo("TestOnly", "Test Button Clicked", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class TestButtonClicked : ButtonClicked
    {
        [NonSerialized] public int Executions;

        protected override bool SetSubsOnlyInRuntime => false;

        public void GatherAgain() => ListenToButtons();

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }

    [EventHandlerInfo("TestOnly", "Test Toggle Changed", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class TestToggleChanged : ToggleChanged
    {
        [NonSerialized] public int Executions;

        protected override bool SetSubsOnlyInRuntime => false;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }

    [EventHandlerInfo("TestOnly", "Test End Edit", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class TestEndEdit : EndEdit
    {
        [NonSerialized] public int Executions;

        protected override bool SetSubsOnlyInRuntime => false;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }

    [EventHandlerInfo("TestOnly", "Test Text Changed", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class TestTextChanged : InputFieldTextChanged
    {
        [NonSerialized] public int Executions;
        [NonSerialized] public Action OnExecute;

        protected override bool SetSubsOnlyInRuntime => false;

        public override bool ExecuteBlock()
        {
            Executions++;
            OnExecute?.Invoke();
            return true;
        }
    }

    [EventHandlerInfo("TestOnly", "Test Slider Changed", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class TestSliderChanged : SliderChanged
    {
        [NonSerialized] public int Executions;

        protected override bool SetSubsOnlyInRuntime => false;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }
}
