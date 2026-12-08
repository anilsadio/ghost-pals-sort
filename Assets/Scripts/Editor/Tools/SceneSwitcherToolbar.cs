using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Toolbars;
using UnityEngine;

namespace GhostPalsSort.Editor.Tools
{
    // "Scenes" dropdown on the main editor toolbar, next to the Play button: lists the scenes enabled in Build Settings
    // and opens the one picked (after offering to save changes). Not available in play mode.
    public static class SceneSwitcherToolbar
    {
        private const string k_Path = "Ghost Pals Sort/Scenes";

        [InitializeOnLoadMethod]
        private static void Register()
        {
            // Refresh once the editor has loaded so the toolbar picks the element up.
            EditorApplication.delayCall += Refresh;
        }

        [MainToolbarElement(k_Path, defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement Create()
        {
            var icon = EditorGUIUtility.IconContent("SceneAsset Icon").image as Texture2D;
            var content = new MainToolbarContent("Scenes", icon, "Open a scene from Build Settings");
            return new MainToolbarDropdown(content, ShowMenu);
        }

        private static void Refresh()
        {
            MainToolbar.Refresh(k_Path);
        }

        private static void ShowMenu(Rect anchor)
        {
            var menu = new GenericMenu();
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            string activePath = EditorSceneManager.GetActiveScene().path;
            bool hasScene = false;
            for (int sceneIndex = 0; sceneIndex < scenes.Length; sceneIndex++)
            {
                EditorBuildSettingsScene scene = scenes[sceneIndex];
                if (!scene.enabled || string.IsNullOrEmpty(scene.path))
                {
                    continue;
                }

                hasScene = true;
                string path = scene.path;
                menu.AddItem(new GUIContent(Path.GetFileNameWithoutExtension(path)), path == activePath,
                    () => OpenScene(path));
            }

            if (!hasScene)
            {
                menu.AddDisabledItem(new GUIContent("No enabled scenes in Build Settings"));
            }

            menu.DropDown(anchor);
        }

        private static void OpenScene(string path)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("Stop Play mode before switching scenes.");
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }
        }
    }
}
