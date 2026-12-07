using GhostPalsSort.Config.Levels;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace GhostPalsSort.App.Flow
{
    public static class LevelOverride
    {
#if UNITY_EDITOR
        private const string k_Key = "GhostPalsSort.PlayLevelOverride";
        private const string k_AssetKey = "GhostPalsSort.PlayLevelOverrideAsset";
#endif

        public static bool TryGet(out int index)
        {
#if UNITY_EDITOR
            EditorPrefs.DeleteKey(k_AssetKey);
            index = EditorPrefs.GetInt(k_Key, -1);
            if (index < 0)
            {
                return false;
            }

            EditorPrefs.DeleteKey(k_Key);
            return true;
#else
            index = -1;
            return false;
#endif
        }

        /// <summary>Reads and deletes the pinned level asset (a level outside the roster).</summary>
        public static bool TryGetAsset(out LevelDefinition level)
        {
#if UNITY_EDITOR
            string path = EditorPrefs.GetString(k_AssetKey, string.Empty);
            if (path.Length == 0)
            {
                level = null;
                return false;
            }

            EditorPrefs.DeleteKey(k_AssetKey);
            level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            return level != null;
#else
            level = null;
            return false;
#endif
        }
    }
}
