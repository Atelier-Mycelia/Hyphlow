using System.Reflection;
using AtMycelia.Hyphlow;
using AtMycelia.Hyphlow.EditorExt;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VScriptingTests.VariableOperations;
using UnityObj = UnityEngine.Object;

namespace VScriptingTests.Variables
{
    /// <summary>
    /// The variable dropdowns share one registry, which gets rebuilt without a local source on
    /// recompiles, leaving play mode and such. They still have to offer private variables.
    /// </summary>
    public class VariableDropdownLocalVarTests
    {
        private GameObject _fcHolder;
        private VariableReferenceDrawerHostWindow _window;

        [TearDown]
        public void TearDown()
        {
            if (_window != null)
            {
                _window.Close();
            }

            UnityObj.DestroyImmediate(_fcHolder);
            VariableRegistry.Rebuild();
        }

        [Test]
        public void VariableReferenceDropdown_RestoresLocalPrivateVarsAfterAGeneralRebuild()
        {
            _fcHolder = new GameObject("VariableDropdownLocalVarTests");
            var flowchart = _fcHolder.AddComponent<Flowchart>();
            var block = (Block)flowchart.CreateBlock(Vector2.zero);
            var variable = flowchart.AddNewVariableOfContentType<GameObject>("zone", _fcHolder);
            variable.Key = "zone";
            var trigger = new Trigger();
            block.EventHandler = trigger;

            var serializedBlock = new SerializedObject(block);
            _window = ScriptableObject.CreateInstance<VariableReferenceDrawerHostWindow>();
            _window.Drawer = new VariableReferenceDrawer();
            typeof(PropertyDrawer).GetField("m_FieldInfo", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(_window.Drawer, typeof(Trigger).GetField("_output",
                    BindingFlags.Instance | BindingFlags.NonPublic));
            _window.SO = serializedBlock;
            _window.VarRefProp = serializedBlock.FindProperty("_hyphandler._output");
            VariableRegistry.Rebuild();

            _window.ShowUtility();
            _window.SendEvent(new Event { type = EventType.Repaint });

            Assert.IsTrue(_window.DidDraw);
            CollectionAssert.Contains(VariableRegistry.GetVarsOfType().Keys,
                $"This/{variable.Key}");
        }
    }
}
