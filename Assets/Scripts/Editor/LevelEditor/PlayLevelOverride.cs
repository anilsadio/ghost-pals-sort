using GhostPalsSort.Config.Levels;
using UnityEditor;

namespace GhostPalsSort.Editor.LevelEditor
{
    public static class PlayLevelOverride
    {
        private const string k_Key = "GhostPalsSort.PlayLevelOverride";
        private const string k_AssetKey = "GhostPalsSort.PlayLevelOverrideAsset";

        public static void Play(LevelDefinition level, RosterPanel list)
        {
            if (level == null || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            int index = list.IndexOf(level);
            if (index < 0)
            {
                EditorPrefs.DeleteKey(k_Key);
                EditorPrefs.SetString(k_AssetKey, AssetDatabase.GetAssetPath(level));
            }
            else
            {
                EditorPrefs.DeleteKey(k_AssetKey);
                EditorPrefs.SetInt(k_Key, index);
            }

            EditorApplication.EnterPlaymode();
        }
    }
}
