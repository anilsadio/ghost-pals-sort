using System;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.App.Services
{
    public sealed class AudioService : IAudioService, IDisposable
    {
        private const int k_SourceCount = 8;

        private readonly AudioConfig m_Config;
        private readonly UnityEngine.AudioSource[] m_Sources = new UnityEngine.AudioSource[k_SourceCount];
        private UnityEngine.GameObject m_Root;
        private int m_NextSource;

        public AudioService(AudioConfig config)
        {
            m_Config = config;
            CreateSources();
        }

        public void Play(SfxId id)
        {
            if (!m_Config.TryGet(id, out AudioConfig.SfxEntry entry))
            {
                return;
            }

            UnityEngine.AudioClip[] clips = entry.Clips;
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            UnityEngine.AudioClip clip = clips[clips.Length == 1 ? 0 : UnityEngine.Random.Range(0, clips.Length)];
            if (clip == null)
            {
                return;
            }

            UnityEngine.AudioSource source = m_Sources[m_NextSource];
            m_NextSource = (m_NextSource + 1) % k_SourceCount;
            source.pitch = 1f + UnityEngine.Random.Range(-entry.PitchJitter, entry.PitchJitter);
            source.PlayOneShot(clip, entry.Volume);
        }

        public void Dispose()
        {
            if (m_Root != null)
            {
                UnityEngine.Object.Destroy(m_Root);
            }
        }

        private void CreateSources()
        {
            m_Root = new UnityEngine.GameObject("Audio");
            for (int sourceIndex = 0; sourceIndex < k_SourceCount; sourceIndex++)
            {
                UnityEngine.AudioSource source = m_Root.AddComponent<UnityEngine.AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                m_Sources[sourceIndex] = source;
            }
        }
    }
}
