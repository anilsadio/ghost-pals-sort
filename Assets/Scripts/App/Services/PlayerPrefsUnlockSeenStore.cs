using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.App.Services
{
    public sealed class PlayerPrefsUnlockSeenStore : IUnlockSeenStore
    {
        public const string KeyPrefix = "gps.unlock_seen.";

        public bool IsSeen(string id)
        {
            return UnityEngine.PlayerPrefs.GetInt(KeyPrefix + id, 0) != 0;
        }

        public void MarkSeen(string id)
        {
            UnityEngine.PlayerPrefs.SetInt(KeyPrefix + id, 1);
            UnityEngine.PlayerPrefs.Save();
        }
    }
}
