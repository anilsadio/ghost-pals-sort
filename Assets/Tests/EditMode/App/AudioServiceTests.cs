using System.Linq;
using GhostPalsSort.App.Services;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.App.Tests
{
    [TestFixture]
    public sealed class AudioServiceTests
    {
        private AudioConfig m_Config;
        private AudioClip m_Clip;
        private FakeGameSettings m_Settings;
        private AudioService m_Service;

        [SetUp]
        public void SetUp()
        {
            m_Clip = AudioClip.Create("test", 100, 1, 44100, false);
            m_Config = ScriptableObject.CreateInstance<AudioConfig>();
            ConfigureEntry();
            m_Settings = new FakeGameSettings();
            m_Service = new AudioService(m_Config, m_Settings);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(GameObject.Find("Audio"));
            Object.DestroyImmediate(m_Config);
            Object.DestroyImmediate(m_Clip);
        }

        [Test]
        public void Play_SoundOn_UsesAPooledSource()
        {
            m_Service.Play(SfxId.Lift);

            Assert.That(Sources().Any(source => source.pitch != 1f), Is.True);
        }

        [Test]
        public void Play_SoundOff_TouchesNoSource()
        {
            m_Settings.SetSoundOn(false);

            m_Service.Play(SfxId.Lift);

            Assert.That(Sources().All(source => source.pitch == 1f), Is.True);
        }

        private static AudioSource[] Sources()
        {
            return GameObject.Find("Audio").GetComponents<AudioSource>();
        }

        private void ConfigureEntry()
        {
            var serialized = new SerializedObject(m_Config);
            SerializedProperty entries = serialized.FindProperty("m_Entries");
            entries.arraySize = 1;
            SerializedProperty entry = entries.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("m_Id").intValue = (int)SfxId.Lift;
            entry.FindPropertyRelative("m_Volume").floatValue = 1f;
            entry.FindPropertyRelative("m_PitchJitter").floatValue = 0.5f;
            SerializedProperty clips = entry.FindPropertyRelative("m_Clips");
            clips.arraySize = 1;
            clips.GetArrayElementAtIndex(0).objectReferenceValue = m_Clip;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
