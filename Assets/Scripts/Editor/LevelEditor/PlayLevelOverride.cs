using GhostPalsSort.Config.Levels;
using UnityEditor;

namespace GhostPalsSort.Editor.LevelEditor
{
    public static class PlayLevelOverride
    {
        private const string k_Key = "GhostPalsSort.PlayLevelOverride";

        public static void Play(LevelDefinition level, RosterPanel list)
        {
            if (level == null || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            int index = list.IndexOf(level);
            if (index < 0)
            {
                EditorUtility.DisplayDialog("Play this level", "This level is not in the roster. Add it to the roster first (left column).", "OK");
                return;
            }

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt(k_Key, index);
            EditorApplication.EnterPlaymode();
        }
    }
}
