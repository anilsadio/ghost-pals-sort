using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.App.Services
{
    public sealed class PlayerPrefsSaveService : ISaveService
    {
        public const string LevelIndexKey = "gps.level_index";

        public int LevelIndex
        {
            get => UnityEngine.PlayerPrefs.GetInt(LevelIndexKey, 0);
            set
            {
                UnityEngine.PlayerPrefs.SetInt(LevelIndexKey, value);
                UnityEngine.PlayerPrefs.Save();
            }
        }
    }
}
