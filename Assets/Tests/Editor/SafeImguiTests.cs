using AtMycelia.Hyphlow.EditorExt;
using NUnit.Framework;
using UnityEngine;

namespace VScriptingTests
{
    public class SafeImguiTests
    {
        [Test]
        public void Draw_LetsExitGuiExceptionThrough()
        {
            Assert.Throws<ExitGUIException>(() => SafeIMGUI.Draw(() => throw new ExitGUIException(), "Test"));
        }
    }
}
