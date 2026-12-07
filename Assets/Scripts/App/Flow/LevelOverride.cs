using GhostPalsSort.Config.Levels;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace GhostPalsSort.App.Flow
{
    public static class LevelOverride
    {
        public static bool TryGet(out int index)
        {
#if UNITY_EDITOR
            index = EditorPrefs.GetInt(LevelOverrideKeys.Index, -1);
            if (index < 0)
            {
                return false;
            }

            EditorPrefs.DeleteKey(LevelOverrideKeys.Index);
            return true;
#else
            index = -1;
            return false;
#endif
        }

        public static bool TryGetAsset(out LevelDefinition level)
        {
#if UNITY_EDITOR
            string path = EditorPrefs.GetString(LevelOverrideKeys.Asset, string.Empty);
            if (path.Length == 0)
            {
                level = null;
                return false;
            }

            EditorPrefs.DeleteKey(LevelOverrideKeys.Asset);
            level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            return level != null;
#else
            level = null;
            return false;
#endif
        }
    }
}
