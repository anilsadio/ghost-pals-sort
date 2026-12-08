using GhostPalsSort.App.Flow;
using GhostPalsSort.Config.Levels;
using UnityEditor;

namespace GhostPalsSort.Editor.LevelEditor
{
    public static class PlayLevelOverride
    {
        public static void Play(LevelDefinition level, IRosterQuery roster)
        {
            if (level == null || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            int index = roster.IndexOf(level);
            if (index < 0)
            {
                EditorPrefs.DeleteKey(LevelOverrideKeys.Index);
                EditorPrefs.SetString(LevelOverrideKeys.Asset, AssetDatabase.GetAssetPath(level));
            }
            else
            {
                EditorPrefs.DeleteKey(LevelOverrideKeys.Asset);
                EditorPrefs.SetInt(LevelOverrideKeys.Index, index);
            }

            EditorApplication.EnterPlaymode();
        }
    }
}
