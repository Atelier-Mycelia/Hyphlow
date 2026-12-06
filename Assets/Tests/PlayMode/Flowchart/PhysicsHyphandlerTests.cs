using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Collision = AtMycelia.Hyphlow.Collision;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers the physics Hyphandlers against real physics messages. ExecuteBlock is only
    /// counted. Everything is set up far from the origin to stay clear of other objects.
    /// </summary>
    public class PhysicsHyphandlerTests
    {
        private static readonly Vector3 _spot = new Vector3(500f, 500f, 500f);

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            GameObject fcHolder = Spawn("Flowchart");
            _flowchart = fcHolder.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
        }

        [TearDown]
        public void TearDown()
        {
            _spawned.ForEach(UnityObj.DestroyImmediate);
            _spawned.Clear();
        }

        private GameObject Spawn(string name)
        {
            var spawned = new GameObject($"PhysicsHyphandlerTests_{name}");
            spawned.transform.position = _spot;
            _spawned.Add(spawned);
            return spawned;
        }

        private static IEnumerator LetPhysicsRun()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        private GameObject SpawnSensor(bool isTrigger)
        {
            GameObject sensor = Spawn("Sensor");
            sensor.AddComponent<BoxCollider>().isTrigger = isTrigger;
            return sensor;
        }

        private Collider SpawnIntruder()
        {
            GameObject intruder = Spawn("Intruder");
            var collider = intruder.AddComponent<BoxCollider>();
            intruder.AddComponent<Rigidbody>().useGravity = false;
            return collider;
        }

        private static THandler Watching<THandler>(THandler handler, GameObject target)
            where THandler : PhysicsHyphandler
        {
            handler.ToWatch.SetFor(typeof(GameObject));
            handler.ToWatch.BoxedValue = target;
            return handler;
        }

        [UnityTest]
        public IEnumerator Trigger_ExecutesOnce_AndOutputsTheCollider()
        {
            var output = _flowchart.AddNewVariableOfContentType<Collider>("other", null);
            var handler = Watching(new CountingTrigger(), SpawnSensor(true));
            handler.Output.Variable = output;
            _block.EventHandler = handler;

            Collider intruder = SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreEqual(1, handler.Executions);
            Assert.AreSame(intruder, output.BoxedValue);
        }

        [UnityTest]
        public IEnumerator Trigger_IgnoresTagsNotInItsFilter()
        {
            var handler = Watching(new CountingTrigger(), SpawnSensor(true));
            handler.TagFilter.Filters.Add(new StringData("Player"));
            _block.EventHandler = handler;

            SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreEqual(0, handler.Executions);
        }

        [UnityTest]
        public IEnumerator Trigger_SetToExit_ExecutesOnlyOnLeaving()
        {
            var handler = Watching(new CountingTrigger(), SpawnSensor(true));
            handler.FireOn = PhysicsHyphandler.PhysicsMessageType.Exit;
            _block.EventHandler = handler;

            Collider intruder = SpawnIntruder();
            yield return LetPhysicsRun();
            Assert.AreEqual(0, handler.Executions);

            intruder.attachedRigidbody.position = _spot + Vector3.right * 20f;
            yield return LetPhysicsRun();
            Assert.AreEqual(1, handler.Executions);
        }

        [UnityTest]
        public IEnumerator Trigger_WithNothingToWatch_WatchesTheFlowchartObject()
        {
            _flowchart.gameObject.AddComponent<BoxCollider>().isTrigger = true;
            var handler = new CountingTrigger();
            _block.EventHandler = handler;

            SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreEqual(1, handler.Executions);
        }

        [UnityTest]
        public IEnumerator Trigger_RemovedHandler_Unsubscribes()
        {
            var handler = Watching(new CountingTrigger(), SpawnSensor(true));
            _block.EventHandler = handler;
            _block.EventHandler = null;

            SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreEqual(0, handler.Executions);
        }

        [UnityTest]
        public IEnumerator Trigger_WorksWith2dPhysics()
        {
            GameObject sensor = Spawn("Sensor2d");
            sensor.AddComponent<BoxCollider2D>().isTrigger = true;
            var handler = Watching(new CountingTrigger(), sensor);
            _block.EventHandler = handler;

            GameObject intruder = Spawn("Intruder2d");
            intruder.AddComponent<BoxCollider2D>();
            intruder.AddComponent<Rigidbody2D>().gravityScale = 0f;
            yield return LetPhysicsRun();

            Assert.AreEqual(1, handler.Executions);
        }

        [UnityTest]
        public IEnumerator LegacyCollision_ExecutesOncePerHit()
        {
            // Legacy handlers watch their own object unless told otherwise
            _flowchart.gameObject.AddComponent<BoxCollider>();
            var handler = _flowchart.gameObject.AddComponent<CountingLegacyCollision>();
            handler.ParentBlock = _block;
            _block.EventHandler = handler;

            SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreEqual(1, handler.Executions);
        }

        [UnityTest]
        public IEnumerator Trigger_OutputsTheHitObject_ToAGameObjectVariable()
        {
            var output = _flowchart.AddNewVariableOfContentType<GameObject>("other", null);
            var handler = Watching(new CountingTrigger(), SpawnSensor(true));
            handler.Output.Variable = output;
            _block.EventHandler = handler;

            Collider intruder = SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreSame(intruder.gameObject, output.BoxedValue);
        }

        [UnityTest]
        public IEnumerator Trigger_OutputsTheHitObjectsTransform_ToATransformVariable()
        {
            var output = _flowchart.AddNewVariableOfContentType<Transform>("other", null);
            var handler = Watching(new CountingTrigger(), SpawnSensor(true));
            handler.Output.Variable = output;
            _block.EventHandler = handler;

            Collider intruder = SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreSame(intruder.transform, output.BoxedValue);
        }

        [UnityTest]
        public IEnumerator Trigger_OutputsAComponentOfTheHitObject_ToAComponentTypedVariable()
        {
            var output = _flowchart.AddNewVariableOfContentType<Rigidbody>("body", null);
            var handler = Watching(new CountingTrigger(), SpawnSensor(true));
            handler.Output.Variable = output;
            _block.EventHandler = handler;

            Collider intruder = SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreSame(intruder.GetComponent<Rigidbody>(), output.BoxedValue);
        }

        [UnityTest]
        public IEnumerator Trigger_WarnsOnce_WhenTheHitObjectLacksTheOutputsComponent()
        {
            var output = _flowchart.AddNewVariableOfContentType<AudioSource>("sound", null);
            var handler = Watching(new CountingTrigger(), SpawnSensor(true));
            handler.Output.Variable = output;
            _block.EventHandler = handler;
            LogAssert.Expect(LogType.Warning, new Regex(@"nothing that the output variable '.*' \(AudioSource\)"));

            SpawnIntruder();
            SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreEqual(2, handler.Executions);
            Assert.IsTrue(output.BoxedValue == null);
        }

        [UnityTest]
        public IEnumerator Trigger_WarnsAndExecutes_WhenTheOutputIsOfTheOtherDimension()
        {
            var output = _flowchart.AddNewVariableOfContentType<Collider2D>("other", null);
            var handler = Watching(new CountingTrigger(), SpawnSensor(true));
            handler.Output.Variable = output;
            _block.EventHandler = handler;
            LogAssert.Expect(LogType.Warning, new Regex(@"nothing that the output variable '.*' \(Collider2D\)"));

            SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreEqual(1, handler.Executions);
            Assert.IsTrue(output.BoxedValue == null);
        }

        [UnityTest]
        public IEnumerator Collision_OutputsTheCollision_ToAnObjectVariable()
        {
            // There's no variable type for Collision, so this is how it can be kept
            var output = _flowchart.AddNewVariableOfContentType<object>("hit", null);
            var handler = Watching(new CountingCollision(), SpawnSensor(false));
            handler.Output.Variable = output;
            _block.EventHandler = handler;

            Collider intruder = SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.IsInstanceOf<UnityEngine.Collision>(output.BoxedValue);
            Assert.AreSame(intruder, ((UnityEngine.Collision)output.BoxedValue).collider);
        }

        [UnityTest]
        public IEnumerator Collision_OutputsTheHitObject_ToAGameObjectVariable()
        {
            var output = _flowchart.AddNewVariableOfContentType<GameObject>("other", null);
            var handler = Watching(new CountingCollision(), SpawnSensor(false));
            handler.Output.Variable = output;
            _block.EventHandler = handler;

            Collider intruder = SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreSame(intruder.gameObject, output.BoxedValue);
        }

        [UnityTest]
        public IEnumerator Collision_ExecutesOncePerHit()
        {
            var handler = Watching(new CountingCollision(), SpawnSensor(false));
            _block.EventHandler = handler;

            SpawnIntruder();
            yield return LetPhysicsRun();

            Assert.AreEqual(1, handler.Executions);
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Trigger", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingTrigger : Trigger
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Collision", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingCollision : Collision
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }
}
