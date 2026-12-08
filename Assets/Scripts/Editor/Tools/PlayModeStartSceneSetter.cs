using UnityEditor;
using UnityEditor.SceneManagement;

namespace GhostPalsSort.Editor.Tools
{
    [InitializeOnLoad]
    public static class PlayModeStartSceneSetter
    {
        private const string k_BootScenePath = "Assets/Scenes/Boot.unity";
        private const string k_RunningTestsKey = "GhostPalsSort.RunningPlayModeTests";

        static PlayModeStartSceneSetter()
        {
            EditorApplication.delayCall += Apply;
        }

        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SessionState.GetBool(k_RunningTestsKey, false))
            {
                return;
            }

            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(k_BootScenePath);
        }
    }
}
