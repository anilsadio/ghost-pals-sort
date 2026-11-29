#if UNITY_EDITOR
using UnityEditor;
#endif

namespace GhostPalsSort.App.Flow
{
    public static class LevelOverride
    {
#if UNITY_EDITOR
        private const string k_Key = "GhostPalsSort.PlayLevelOverride";
#endif

        public static bool TryGet(out int index)
        {
#if UNITY_EDITOR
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
    }
}
