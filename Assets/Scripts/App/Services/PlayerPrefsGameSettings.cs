using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.App.Services
{
    public sealed class PlayerPrefsGameSettings : IGameSettings
    {
        public const string SoundOnKey = "gps.sound_on";
        public const string HapticsOnKey = "gps.haptics_on";

        public bool SoundOn => UnityEngine.PlayerPrefs.GetInt(SoundOnKey, 1) != 0;
        public bool HapticsOn => UnityEngine.PlayerPrefs.GetInt(HapticsOnKey, 1) != 0;

        public void SetSoundOn(bool value)
        {
            Store(SoundOnKey, value);
        }

        public void SetHapticsOn(bool value)
        {
            Store(HapticsOnKey, value);
        }

        private static void Store(string key, bool value)
        {
            UnityEngine.PlayerPrefs.SetInt(key, value ? 1 : 0);
            UnityEngine.PlayerPrefs.Save();
        }
    }
}
