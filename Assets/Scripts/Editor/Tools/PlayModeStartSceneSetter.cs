using UnityEditor;
using UnityEditor.SceneManagement;

namespace GhostPalsSort.Editor.Tools
{
    [InitializeOnLoad]
    public static class PlayModeStartSceneSetter
    {
        private const string k_BootScenePath = "Assets/Scenes/Boot.unity";

        static PlayModeStartSceneSetter()
        {
            EditorApplication.delayCall += Apply;
        }

        private static void Apply()
        {
            SceneAsset bootScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(k_BootScenePath);
            EditorSceneManager.playModeStartScene = bootScene;
        }
    }
}
