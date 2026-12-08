using System;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace GhostPalsSort.App.Services
{
    public sealed class AudioService : IAudioService, IDisposable
    {
        private readonly AudioConfig m_Config;
        private readonly IGameSettings m_Settings;
        private readonly AudioSource[] m_Sources;
        private GameObject m_Root;
        private int m_NextSource;

        public AudioService(AudioConfig config, IGameSettings settings)
        {
            m_Config = config;
            m_Settings = settings;
            m_Sources = new AudioSource[config.SourcePoolSize];
            CreateSources();
        }

        public void Play(SfxId id)
        {
            if (!m_Settings.SoundOn || !m_Config.TryGet(id, out AudioConfig.SfxEntry entry))
            {
                return;
            }

            AudioClip[] clips = entry.Clips;
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            AudioClip clip = clips[clips.Length == 1 ? 0 : Random.Range(0, clips.Length)];
            if (clip == null)
            {
                return;
            }

            AudioSource source = m_Sources[m_NextSource];
            m_NextSource = (m_NextSource + 1) % m_Sources.Length;
            source.pitch = 1f + Random.Range(-entry.PitchJitter, entry.PitchJitter);
            source.PlayOneShot(clip, entry.Volume);
        }

        public void Dispose()
        {
            if (m_Root != null)
            {
                Object.Destroy(m_Root);
            }
        }

        private void CreateSources()
        {
            m_Root = new GameObject("Audio");
            for (int sourceIndex = 0; sourceIndex < m_Sources.Length; sourceIndex++)
            {
                AudioSource source = m_Root.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                m_Sources[sourceIndex] = source;
            }
        }
    }
}
