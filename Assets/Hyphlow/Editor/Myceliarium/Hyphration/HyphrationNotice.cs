using System.Collections.Generic;
using System.Linq;
using AtMycelia.Myceliarium;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using LegacyVar = AtMycelia.Hyphlow.Variable;
using StringSplitOps = System.StringSplitOptions;

namespace AtMycelia.Hyphlow.MyceliariumInt
{
	/// <summary>
	/// Points users to Hyphration when they open a scene with Fungus-era variables. Links to
	/// those wait for Hyphration to give the variables IDs, so until then the commands using
	/// them can act as if no variable were set. Each scene is mentioned once per session.
	/// </summary>
	[InitializeOnLoad]
	internal static class HyphrationNotice
	{
		private const string NoticedKey = "AtMycelia.Hyphlow.HyphrationNotice.Noticed";
		private const string LinkAttribute = "openhyphration";

		static HyphrationNotice()
		{
			EditorSceneManager.sceneOpened += OnSceneOpened;
			EditorGUI.hyperLinkClicked += OnHyperLinkClicked;
			// Scenes open at startup (or across an assembly reload) don't raise sceneOpened
			EditorApplication.delayCall += CheckOpenScenes;
		}

		// Right away rather than a tick later, since an unfocused editor may not tick for a
		// while. The scene is fully loaded by now.
		private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
		{
			CheckScene(scene);
		}

		/// <summary>
		/// Set while Hyphration opens scenes to migrate them, since telling the user to
		/// migrate those would only be noise.
		/// </summary>
		internal static bool IsPaused { get; set; }

		/// <summary>
		/// Logs the notice if the scene needs one and hasn't had it this session. Returns
		/// whether it did.
		/// </summary>
		internal static bool CheckScene(Scene scene)
		{
			bool checkable = !IsPaused && scene.IsValid() && scene.isLoaded &&
				!string.IsNullOrEmpty(scene.path) &&
				!EditorApplication.isPlayingOrWillChangePlaymode;
			if (!checkable || WasNoticed(scene.path))
			{
				return false;
			}

			List<LegacyVar> fungusVariables = FungusVariablesIn(scene);
			if (fungusVariables.Count == 0)
			{
				return false;
			}

			MarkNoticed(scene.path);
			Notify(scene, fungusVariables);
			return true;
		}

		// Kept for the session, so assembly reloads don't bring the notice back
		private static bool WasNoticed(string scenePath)
		{
			return NoticedPaths().Contains(scenePath);
		}

		private static List<string> NoticedPaths()
		{
			string stored = SessionState.GetString(NoticedKey, string.Empty);
			IList<string> split = stored.Split(_byNewline, StringSplitOps.RemoveEmptyEntries);
			return split.ToList();
		}

		private static char[] _byNewline = new [] { '\n' };

		// Inactive objects included, since their variables are just as unlinked
		internal static List<LegacyVar> FungusVariablesIn(Scene scene)
		{
			var results = new List<LegacyVar>();
			IList<GameObject> allRootsInScene = scene.GetRootGameObjects();
			foreach (GameObject root in allRootsInScene)
			{
				LegacyVar[] legacies = root.GetComponentsInChildren<LegacyVar>(true);
				foreach (LegacyVar legacy in legacies)
				{
					if (!LegacyVar.CanBeLinkedTo(legacy))
					{
						results.Add(legacy);
					}
				}
			}

			return results;
		}

		private static void MarkNoticed(string scenePath)
		{
			List<string> paths = NoticedPaths();
			paths.Add(scenePath);
			string updatedPaths = string.Join("\n", paths);
			SessionState.SetString(NoticedKey, updatedPaths);
		}

		private static void Notify(Scene scene, List<LegacyVar> fungusVariables)
		{
			string[] flowchartNames = fungusVariables.Select(legacy => legacy.gameObject.name)
				.Distinct()
				.ToArray();
			string formattedFcNames = string.Join(", ", flowchartNames);
			string logMessage = $"[Hyphration] Scene '{scene.name}' has {fungusVariables.Count} " +
				$"Fungus-era variable(s), on {formattedFcNames}. Commands using them may act " +
				$"as if no variable were set until the scene is migrated with Hyphration " + 
				$"(Control Panel > Hyphlow > Hyphration). <a {LinkAttribute}=\"\">Open the " + 
				$"Control Panel</a>";
			LegacyVar firstVar = fungusVariables[0];
			Debug.LogWarning(logMessage, firstVar);

			var sceneView = SceneView.lastActiveSceneView;
			if (sceneView != null)
			{
				string notification = "This scene has Fungus-era variables.\n" +
					"See the Console about migrating it with Hyphration.";
				sceneView.ShowNotification(new GUIContent(notification));
			}
		}

		private static void CheckOpenScenes()
		{
			for (int i = 0; i < SceneManager.sceneCount; i++)
			{
				Scene currentScene = SceneManager.GetSceneAt(i);
				CheckScene(currentScene);
			}
		}

		

		

		private static void OnHyperLinkClicked(EditorWindow window, HyperLinkClickedEventArgs args)
		{
			if (args.hyperLinkData.ContainsKey(LinkAttribute))
			{
				AtMyceliaControlPanel.BringUp();
			}
		}

		

		
	}
}
