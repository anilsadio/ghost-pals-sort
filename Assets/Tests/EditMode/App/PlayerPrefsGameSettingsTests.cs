using GhostPalsSort.App.Services;
using NUnit.Framework;
using UnityEngine;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class PlayerPrefsGameSettingsTests
    {
        private int m_SavedSound;
        private int m_SavedHaptics;
        private PlayerPrefsGameSettings m_Settings;

        [SetUp]
        public void SetUp()
        {
            m_SavedSound = PlayerPrefs.GetInt(PlayerPrefsGameSettings.SoundOnKey, -1);
            m_SavedHaptics = PlayerPrefs.GetInt(PlayerPrefsGameSettings.HapticsOnKey, -1);
            PlayerPrefs.DeleteKey(PlayerPrefsGameSettings.SoundOnKey);
            PlayerPrefs.DeleteKey(PlayerPrefsGameSettings.HapticsOnKey);
            m_Settings = new PlayerPrefsGameSettings();
        }

        [TearDown]
        public void TearDown()
        {
            Restore(PlayerPrefsGameSettings.SoundOnKey, m_SavedSound);
            Restore(PlayerPrefsGameSettings.HapticsOnKey, m_SavedHaptics);
        }

        [Test]
        public void Defaults_BothOn()
        {
            Assert.That((m_Settings.SoundOn, m_Settings.HapticsOn), Is.EqualTo((true, true)));
        }

        [Test]
        public void SetSoundOn_False_RoundTripsAndLeavesHapticsAlone()
        {
            m_Settings.SetSoundOn(false);

            Assert.That((new PlayerPrefsGameSettings().SoundOn, m_Settings.HapticsOn), Is.EqualTo((false, true)));
        }

        [Test]
        public void SetHapticsOn_False_RoundTripsAndLeavesSoundAlone()
        {
            m_Settings.SetHapticsOn(false);

            Assert.That((new PlayerPrefsGameSettings().HapticsOn, m_Settings.SoundOn), Is.EqualTo((false, true)));
        }

        [Test]
        public void SetSoundOn_BackToTrue_ReadsOn()
        {
            m_Settings.SetSoundOn(false);

            m_Settings.SetSoundOn(true);

            Assert.That(m_Settings.SoundOn, Is.True);
        }

        private static void Restore(string key, int saved)
        {
            if (saved < 0)
            {
                PlayerPrefs.DeleteKey(key);
            }
            else
            {
                PlayerPrefs.SetInt(key, saved);
            }

            PlayerPrefs.Save();
        }
    }
}
