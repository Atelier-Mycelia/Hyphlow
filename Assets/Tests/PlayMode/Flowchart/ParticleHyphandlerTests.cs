using System;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartStructure
{
    /// <summary>
    /// Covers the Particle Hyphandler by sending the OnParticle* messages to the watched
    /// object (real ones need a running particle system). ExecuteBlock is only counted.
    /// </summary>
    public class ParticleHyphandlerTests
    {
        private GameObject _fcHolder;
        private GameObject _hit;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            _fcHolder = new GameObject("ParticleHyphandlerTests_Flowchart");
            Flowchart flowchart = _fcHolder.AddComponent<Flowchart>();
            _block = flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";
            _hit = new GameObject("ParticleHyphandlerTests_Hit");
        }

        [TearDown]
        public void TearDown()
        {
            UnityObj.DestroyImmediate(_fcHolder);
            UnityObj.DestroyImmediate(_hit);
        }

        [Test]
        public void RespondsOnlyToTheChosenMessages()
        {
            var handler = new CountingParticle
            {
                FireOn = Particle.ParticleMessageFlags.OnParticleTrigger
            };
            _block.EventHandler = handler;

            _fcHolder.SendMessage("OnParticleCollision", _hit);
            Assert.AreEqual(0, handler.Executions);

            _fcHolder.SendMessage("OnParticleTrigger");
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void Collision_HonorsTheTagFilter()
        {
            var handler = new CountingParticle();
            handler.TagFilter.Filters.Add(new StringData("Respawn"));
            _block.EventHandler = handler;

            _fcHolder.SendMessage("OnParticleCollision", _hit);
            Assert.AreEqual(0, handler.Executions, "Untagged shouldn't pass");

            _hit.tag = "Respawn";
            _fcHolder.SendMessage("OnParticleCollision", _hit);
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void WatchesTheTargetObject_WhenOneIsSet()
        {
            var handler = new CountingParticle
            {
                FireOn = Particle.ParticleMessageFlags.OnParticleTrigger
            };
            handler.ToWatch.SetFor(typeof(GameObject));
            handler.ToWatch.BoxedValue = _hit;
            _block.EventHandler = handler;

            _fcHolder.SendMessage("OnParticleTrigger", SendMessageOptions.DontRequireReceiver);
            Assert.AreEqual(0, handler.Executions);

            _hit.SendMessage("OnParticleTrigger");
            Assert.AreEqual(1, handler.Executions);
        }

        [Test]
        public void RemovedHandler_Unsubscribes()
        {
            var handler = new CountingParticle
            {
                FireOn = Particle.ParticleMessageFlags.OnParticleTrigger
            };
            _block.EventHandler = handler;

            _block.EventHandler = null;
            _fcHolder.SendMessage("OnParticleTrigger");

            Assert.AreEqual(0, handler.Executions);
        }
    }

    [EventHandlerInfo("TestOnly", "Counting Particle", "", showInMenu: false, isTest: true)]
    [Serializable]
    public class CountingParticle : Particle
    {
        [NonSerialized] public int Executions;

        public override bool ExecuteBlock()
        {
            Executions++;
            return true;
        }
    }
}
