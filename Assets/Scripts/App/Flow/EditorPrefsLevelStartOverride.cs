#if UNITY_EDITOR
using GhostPalsSort.Config.Levels;
using UnityEditor;

namespace GhostPalsSort.App.Flow
{
    /// <summary>
    /// Reads the request the level editor leaves in EditorPrefs. A pinned asset wins over a roster index; taking
    /// a request deletes only the key it was read from.
    /// </summary>
    public sealed class EditorPrefsLevelStartOverride : ILevelStartOverride
    {
        public bool TryTake(out LevelStartRequest request)
        {
            if (TryTakePinned(out request))
            {
                return true;
            }

            return TryTakeIndex(out request);
        }

        private static bool TryTakePinned(out LevelStartRequest request)
        {
            request = default;
            string path = EditorPrefs.GetString(LevelOverrideKeys.Asset, string.Empty);
            if (path.Length == 0)
            {
                return false;
            }

            EditorPrefs.DeleteKey(LevelOverrideKeys.Asset);
            var definition = AssetDatabase.LoadAssetAtPath<LevelDefinition>(path);
            if (definition == null)
            {
                return false;
            }

            request = LevelStartRequest.Pinned(LevelDataConverter.Convert(definition));
            return true;
        }

        private static bool TryTakeIndex(out LevelStartRequest request)
        {
            request = default;
            int index = EditorPrefs.GetInt(LevelOverrideKeys.Index, -1);
            if (index < 0)
            {
                return false;
            }

            EditorPrefs.DeleteKey(LevelOverrideKeys.Index);
            request = LevelStartRequest.Roster(index);
            return true;
        }
    }
}
#endif
