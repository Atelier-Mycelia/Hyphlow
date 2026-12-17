using AtMycelia.Amanita;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Reload the current scene
    /// </summary>
    [Serializable]
    [CommandInfo("Scene",
                 "Reload",
                 "Reload the current scene",
                 priority: 1)]
    public class ReloadScene : Hyphommand
    {
        [Tooltip("Image to display while loading the scene")]
        [SerializeField] protected internal Texture2D _loadingImage;

        public override void OnEnter()
        {
            base.OnEnter();
            // No Continue: the scene load takes over from here, like Load Scene
            SceneLoader.LoadScene(SceneManager.GetActiveScene().name, _loadingImage);
        }

        public override string GetSummary()
        {
            return _loadingImage != null ? $"Loading Image: {_loadingImage.name}" : "";
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }
    }
}
