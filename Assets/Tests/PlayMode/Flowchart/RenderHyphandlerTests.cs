using System;
using System.Collections;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers the Render Hyphandler. Most tests send the messages to the watched object; one
    /// has a camera really see an object. ExecuteBlock is only counted.
    /// </summary>
    public class RenderHyphandlerTests
    {
        private static readonly Vector3 _spot = new Vector3(500f, 500f, 500f);

        private GameObject _fcHolder;
        private GameObject _other;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("RenderHyphandlerTests_Flowchart");
            Flowchart flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
            _other = new GameObject("RenderHyphandlerTests_Other");
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
            UnityObj.DestroyImmediate(_other);
        }

        [Test]
        public void RespondsOnlyToTheChosenMessages()
        {
            var handler = new CountingRender
            {
                FireOn = Render.RenderMessageFlags.OnBecameVisible |
                    Render.RenderMessageFlags.OnBecameInvisible
            };
            _block.EventHandler = handler;

            foreach (string message in new[] { "OnRenderObject", "OnWillRenderObject",
                "OnBecameInvisible", "OnBecameVisible" })
            {
                _fcHolder.SendMessage(message);
            }

            Assert.AreEqual(2, handler.Executions);
        }

        [Test]
        public void WatchesTheTargetObject_WhenOneIsSet()
        {
            var handler = new CountingRender();
            handler.ToWatch.SetFor(typeof(GameObject));
            handler.ToWatch.BoxedValue = _other;
            _block.EventHandler = handler;

            _fcHolder.SendMessage("OnWillRenderObject", SendMessageOptions.DontRequireReceiver);
            Assert.AreEqual(0, handler.Executions);

            _other.SendMessage("OnWillRenderObject");
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void RemovedHandler_Unsubscribes()
        {
            var handler = new CountingRender();
            _block.EventHandler = handler;

            _block.EventHandler = null;
            _fcHolder.SendMessage("OnWillRenderObject");

            Assert.AreEqual(0, handler.Executions);
        }

        [UnityTest]
        public IEnumerator BecameVisible_FiresWhenACameraSeesTheObject()
        {
            var cameraHolder = new GameObject("RenderHyphandlerTests_Camera");
            cameraHolder.transform.position = _spot + new Vector3(0f, 0f, -5f);
            cameraHolder.AddComponent<Camera>();
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position = _spot;
            try
            {
                var handler = new CountingRender
                {
                    FireOn = Render.RenderMessageFlags.OnBecameVisible
                };
                handler.ToWatch.SetFor(typeof(GameObject));
                handler.ToWatch.BoxedValue = cube;
                _block.EventHandler = handler;

                for (int i = 0; i < 5 && handler.Executions == 0; i++)
                {
                    yield return null;
                }

                Assert.AreEqual(1, handler.Executions);
            }
            finally
            {
                UnityObj.DestroyImmediate(cube);
                UnityObj.DestroyImmediate(cameraHolder);
            }
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Render", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingRender : Render
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }
}
