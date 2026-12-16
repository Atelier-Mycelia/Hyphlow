using System;
using System.Collections;
using AtMycelia;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers the Hyphandlers that need no notifier component on a target. ExecuteBlock is only
    /// counted, so these are about when the handlers respond.
    /// </summary>
    public class NoNotifierHyphandlerTests
    {
        private GameObject _fcHolder;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("NoNotifierHyphandlerTests_Flowchart");
            Flowchart flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
        }

        [UnityTest]
        public IEnumerator FlowchartEnabled_ExecutesTheFrameAfterEachEnable()
        {
            var handler = new CountingFlowchartEnabled();
            _block.EventHandler = handler;
            Assert.AreEqual(0, handler.Executions, "Shouldn't execute during the enable itself");

            yield return null;
            yield return null;
            Assert.AreEqual(1, handler.Executions);

            _fcHolder.SetActive(false);
            _fcHolder.SetActive(true);
            yield return null;
            yield return null;
            Assert.AreEqual(2, handler.Executions);
        }

        // As a scene loads, a Block can get enabled before its Flowchart does
        [UnityTest]
        public IEnumerator FlowchartEnabled_ExecutesWhenTheBlockGetsEnabledBeforeTheFlowchart()
        {
            Flowchart flowchart = _fcHolder.GetComponent<Flowchart>();
            flowchart.enabled = false;
            var handler = new CountingFlowchartEnabled();
            _block.EventHandler = handler;
            flowchart.enabled = true;

            yield return null;
            yield return null;

            Assert.AreEqual(1, handler.Executions);
        }

        [UnityTest]
        public IEnumerator FlowchartEnabled_DisabledBeforeTheNextFrame_DoesNotExecute()
        {
            var handler = new CountingFlowchartEnabled();
            _block.EventHandler = handler;

            _block.enabled = false;
            yield return null;
            yield return null;

            Assert.AreEqual(0, handler.Executions);
        }

        [Test]
        public void ApplicationState_RespondsOnlyToTheChosenMessages()
        {
            var handler = new CountingApplicationState
            {
                FireOn = ApplicationState.ApplicationMessageFlags.OnApplicationPause |
                    ApplicationState.ApplicationMessageFlags.OnApplicationLoseFocus
            };
            _block.EventHandler = handler;

            // Goes through CommonLib's manager, to cover the relay as well
            GameObject manager = UnityObj.FindFirstObjectByType<CommonLibManager>().gameObject;
            manager.SendMessage("OnApplicationPause", true);
            manager.SendMessage("OnApplicationPause", false);
            manager.SendMessage("OnApplicationFocus", true);
            manager.SendMessage("OnApplicationFocus", false);

            Assert.AreEqual(2, handler.Executions);
        }

        [Test]
        public void ApplicationState_RemovedHandler_Unsubscribes()
        {
            var handler = new CountingApplicationState();
            _block.EventHandler = handler;

            _block.EventHandler = null;
            ApplicationSignals.Quitting.Invoke();

            Assert.AreEqual(0, handler.Executions);
        }

        [Test]
        public void MessageReceived_RespondsOnlyToItsMessage()
        {
            var handler = new CountingMessageReceived();
            handler.Message.Value = "Ping";
            _block.EventHandler = handler;
            Flowchart flowchart = _fcHolder.GetComponent<Flowchart>();

            FlowchartSignals.MessageSent(flowchart, MessageTarget.SameFlowchart, "Pong");
            FlowchartSignals.MessageSent(flowchart, MessageTarget.SameFlowchart, "Ping");

            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void MessageReceived_SameFlowchartMessages_SkipOtherFlowcharts()
        {
            var handler = new CountingMessageReceived();
            handler.Message.Value = "Ping";
            _block.EventHandler = handler;
            var otherHolder = new GameObject("NoNotifierHyphandlerTests_Other");
            Flowchart other = otherHolder.AddComponent<Flowchart>();

            try
            {
                FlowchartSignals.MessageSent(other, MessageTarget.SameFlowchart, "Ping");
                Assert.AreEqual(0, handler.Executions);

                FlowchartSignals.MessageSent(other, MessageTarget.AllFlowcharts, "Ping");
                Assert.AreEqual(1, handler.Executions);
            }
            finally
            {
                UnityObj.DestroyImmediate(otherHolder);
            }
        }

        [Test]
        public void MessageReceived_SendMessageCommand_ReachesIt()
        {
            var handler = new CountingMessageReceived();
            handler.Message.Value = "Ping";
            _block.EventHandler = handler;
            var sender = _fcHolder.AddComponent<AtMycelia.Hyphlow.Legacy.SendMessage>();
            sender.ParentBlock = _block;
            typeof(AtMycelia.Hyphlow.Legacy.SendMessage).GetField("_message", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)
                .SetValue(sender, new StringData("Ping"));

            sender.OnEnter();

            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void MessageReceived_RemovedHandler_Unsubscribes()
        {
            var handler = new CountingMessageReceived();
            handler.Message.Value = "Ping";
            _block.EventHandler = handler;

            _block.EventHandler = null;
            FlowchartSignals.MessageSent(_fcHolder.GetComponent<Flowchart>(),
                MessageTarget.AllFlowcharts, "Ping");

            Assert.AreEqual(0, handler.Executions);
        }

        [Test]
        public void InputAction_EnablesTheAction_AndExecutesUntilRemoved()
        {
            Gamepad gamepad = InputSystem.AddDevice<Gamepad>();
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputAction action = asset.AddActionMap("Test").AddAction("Press",
                InputActionType.Button, $"{gamepad.path}/buttonSouth");
            InputActionReference reference = InputActionReference.Create(action);
            // Without these, the Input System can drop the fake press when Unity has focus but the
            // Game view doesn't, which is what running from the Test Runner window does
            InputSettings settings = InputSystem.settings;
            InputSettings.BackgroundBehavior oldBackground = settings.backgroundBehavior;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSettings.EditorInputBehaviorInPlayMode oldEditorBehavior =
                settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            try
            {
                var handler = new CountingInputAction { InputAction = reference };
                _block.EventHandler = handler;
                Assert.IsTrue(action.enabled);

                Press(gamepad);
                Assert.AreEqual(1, handler.Executions);

                _block.EventHandler = null;
                Assert.IsTrue(action.enabled, "Others may be using the action");
                Press(gamepad);
                Assert.AreEqual(1, handler.Executions);
            }
            finally
            {
                settings.backgroundBehavior = oldBackground;
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = oldEditorBehavior;
#endif
                action.Disable();
                UnityObj.DestroyImmediate(reference);
                UnityObj.DestroyImmediate(asset);
                InputSystem.RemoveDevice(gamepad);
            }
        }

        private static void Press(Gamepad gamepad)
        {
            InputSystem.QueueStateEvent(gamepad, new GamepadState(GamepadButton.South));
            InputSystem.Update();
            InputSystem.QueueStateEvent(gamepad, new GamepadState());
            InputSystem.Update();
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Flowchart Enabled", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingFlowchartEnabled : FlowchartEnabled
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Application State", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingApplicationState : ApplicationState
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Message Received", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingMessageReceived : MessageReceived
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Input Action", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingInputAction : InputActionEventHandler
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }
}
