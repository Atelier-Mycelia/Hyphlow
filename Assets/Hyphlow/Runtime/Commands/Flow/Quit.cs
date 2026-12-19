using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Quits the application. Does not work in Editor or Webplayer builds. Shouldn't generally be used on iOS.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Quit",
                 "Quits the application. Does not work in Editor or Webplayer builds. Shouldn't generally be used on iOS.",
                 priority: 1)]
    public class Quit : Hyphommand
    {
        public override void OnEnter()
        {
            base.OnEnter();
            Application.Quit();

            // On platforms that don't support Quit we just continue onto the next command
            Continue();
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
