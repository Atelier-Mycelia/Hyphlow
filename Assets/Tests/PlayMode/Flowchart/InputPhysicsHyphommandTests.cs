using System.Collections;
using System.Reflection;
using AtMycelia.Hyphlow;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.FlowchartLifecycle
{
    /// <summary>
    /// Covers the plain C# Physics and Priority Commands running in a Block.
    /// </summary>
    public class InputPhysicsHyphommandTests
    {
        private GameObject _go;
        private GameObject _bodyGo;
        private Flowchart _flowchart;
        private Block _block;

        [SetUp]
        public void SetUp()
        {
            FungusPrioritySignals.DoResetPriority();
            _go = new GameObject("InputPhysicsHyphommandTests_Flowchart");
            _flowchart = _go.AddComponent<Flowchart>();
            _block = _flowchart.CreateBlock(Vector2.zero) as Block;
            _block.BlockName = "TestBlock";

            _bodyGo = new GameObject("InputPhysicsHyphommandTests_Body");
            _bodyGo.AddComponent<Rigidbody2D>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_block != null && _block.IsExecuting)
            {
                _block.Stop();
            }

            FungusPrioritySignals.DoResetPriority();
            UnityObj.DestroyImmediate(_go);
            UnityObj.DestroyImmediate(_bodyGo);
            Flowchart.ResetStaticsForTest();
        }

        private void Add(Hyphommand command)
        {
            _block.Add(command, triggerSignals: false);
            _block.UpdateIndentLevels();
        }

        private IEnumerator Run()
        {
            bool done = false;
            _flowchart.ExecuteBlock(_block, 0, () => done = true);
            for (int frame = 0; frame < 120 && !done; frame++)
            {
                yield return null;
            }

            Assert.IsTrue(done, "The Block never finished.");
        }

        private static void Set(object target, string field, object value)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            target.GetType().GetField(field, flags).SetValue(target, value);
        }

        private static object Get(object target, string field)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            return target.GetType().GetField(field, flags).GetValue(target);
        }

        private Rigidbody2D Body => _bodyGo.GetComponent<Rigidbody2D>();

        private static void Target(object command, Rigidbody2D body)
        {
            ((RigidbodyTwoDData)Get(command, "_rb")).Value = body;
        }

        [UnityTest]
        public IEnumerator PriorityCommands_ChangeTheDepth_AndCountReportsIt()
        {
            Muscariable count = _flowchart.AddNewVariableOfContentType<int>("depth", 0);
            count.Key = "depth";
            var report = new FungusPriorityCount();
            Set(report, "_outVar", new VariableReference { Variable = count });
            Add(new FungusPriorityIncrease());
            Add(new FungusPriorityIncrease());
            Add(new FungusPriorityDecrease());
            Add(report);

            yield return Run();

            Assert.AreEqual(1, FungusPrioritySignals.CurrentPriorityDepth);
            Assert.AreEqual(1, (int)count.BoxedValue);
        }

        [UnityTest]
        public IEnumerator PriorityReset_ZeroesTheDepth()
        {
            Add(new FungusPriorityIncrease());
            Add(new FungusPriorityIncrease());
            Add(new FungusPriorityReset());

            yield return Run();

            Assert.AreEqual(0, FungusPrioritySignals.CurrentPriorityDepth);
        }

        [UnityTest]
        public IEnumerator AddForce2D_ChangesTheVelocity()
        {
            var command = new AddForce2D();
            Target(command, Body);
            Set(command, "_forceMode", ForceMode2D.Impulse);
            ((Vector2Data)Get(command, "_force")).Value = new Vector2(2f, 0f);
            ((FloatData)Get(command, "_forceScaleFactor")).Value = 3f;
            Add(command);

            yield return Run();

            // Impulse / mass: the body weighs 1
            Assert.AreEqual(6f, Body.GetLinearVelocity().x, 0.001f);
        }

        [UnityTest]
        public IEnumerator AddTorque2D_ChangesTheAngularVelocity()
        {
            var command = new AddTorque2D();
            Target(command, Body);
            Set(command, "_forceMode", ForceMode2D.Impulse);
            ((FloatData)Get(command, "_force")).Value = 1f;
            Add(command);

            yield return Run();

            Assert.AreNotEqual(0f, Body.angularVelocity);
        }

        [UnityTest]
        public IEnumerator StopMotion2D_StopsWhatItIsToldTo()
        {
            // A physics step can land before the assert. Kinematic, so gravity and damping
            // can't change the velocities in it.
            Body.bodyType = RigidbodyType2D.Kinematic;
            Body.angularVelocity = 5f;
            Body.SetLinearVelocity(new Vector2(3f, 4f));
            var command = new StopMotionRigidBody2D();
            Target(command, Body);
            Set(command, "_motionToStop", StopMotionRigidBody2D.Motion.Velocity);
            Add(command);

            yield return Run();

            Assert.AreEqual(Vector2.zero, Body.GetLinearVelocity());
            Assert.AreEqual(5f, Body.angularVelocity, 0.001f);
        }

        [UnityTest]
        public IEnumerator PhysicsCommands_WithoutABody_LogAnErrorAndCarryOn()
        {
            Add(new AddForce2D());
            Add(new AddTorque2D());
            Add(new StopMotionRigidBody2D());
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("No Rigidbody2D to add force to"));
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("No Rigidbody2D to add torque to"));
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("No Rigidbody2D to stop"));

            yield return Run();
        }
    }

    // Unity 6 renamed velocity to linearVelocity
    internal static class Rigidbody2DVelocityExtensions
    {
        public static Vector2 GetLinearVelocity(this Rigidbody2D body)
        {
#if UNITY_6000_0_OR_NEWER
            return body.linearVelocity;
#else
            return body.velocity;
#endif
        }


        public static void SetLinearVelocity(this Rigidbody2D body, Vector2 value)
        {
#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = value;
#else
            body.velocity = value;
#endif
        }
    }
}
