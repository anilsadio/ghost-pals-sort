using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.App.Services
{
    public sealed class PlayerPrefsSaveService : ISaveService
    {
        private const string k_LevelIndexKey = "gps.level_index";

        public int LevelIndex
        {
            get => UnityEngine.PlayerPrefs.GetInt(k_LevelIndexKey, 0);
            set
            {
                UnityEngine.PlayerPrefs.SetInt(k_LevelIndexKey, value);
                UnityEngine.PlayerPrefs.Save();
            }
        }
    }
}
