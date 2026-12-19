using AtMycelia.Amanita;
using System;
using UnityEngine;

namespace AtMycelia.Hyphlow
{
    /// <summary>
    /// Loads a new Unity scene and displays an optional loading image. This is useful
    /// for splitting a large game across multiple scene files to reduce peak memory
    /// usage. Previously loaded assets will be released before loading the scene to free up memory.
    /// The scene to be loaded must be added to the scene list in Build Settings.
    /// </summary>
    [Serializable]
    [CommandInfo("Flow",
                 "Load Scene",
                 "Loads a new Unity scene and displays an optional loading image. This is useful " +
                 "for splitting a large game across multiple scene files to reduce peak memory " +
                 "usage. Previously loaded assets will be released before loading the scene to free up memory. " +
                 "The scene to be loaded must be added to the scene list in Build Settings.",
                 priority: 1)]
    public class LoadScene : Hyphommand
    {
        [Tooltip("Name of the scene to load. The scene must also be added to the build settings.")]
        [SerializeField] protected internal StringData _sceneName = new StringData("");

        [Tooltip("Image to display while loading the scene")]
        [SerializeField] protected internal Texture2D _loadingImage;

        protected override void RefreshVariableDataCache()
        {
            base.RefreshVariableDataCache();
            _variableDataCache.Add(_sceneName);
        }

        public override void OnEnter()
        {
            base.OnEnter();
            // No Continue: the scene load takes over from here
            SceneLoader.LoadScene(_sceneName.Value, _loadingImage);
        }

        public override string GetSummary()
        {
            if (_sceneName.Value.Length == 0)
            {
                return "Error: No scene name selected";
            }
            return _sceneName.Value;
        }

        public override Color GetButtonColor()
        {
            return CommandColors.Flow;
        }

        public override bool HasReference(IVariable variable)
        {
            return ReferenceEquals(_sceneName.VarRef, variable) ||
                base.HasReference(variable);
        }
    }
}
