using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Services;
using UnityEngine;

namespace GhostPalsSort.Config
{
    [CreateAssetMenu(menuName = "GhostPalsSort/AudioConfig", fileName = "AudioConfig")]
    public sealed class AudioConfig : ScriptableObject
    {
        [Serializable]
        public sealed class SfxEntry
        {
            [SerializeField] private SfxId m_Id;
            [SerializeField] private AudioClip[] m_Clips;
            [SerializeField, Range(0f, 1f)] private float m_Volume = 1f;
            [SerializeField, Range(0f, 0.5f)] private float m_PitchJitter;

            public SfxId Id => m_Id;
            public AudioClip[] Clips => m_Clips;
            public float Volume => m_Volume;
            public float PitchJitter => m_PitchJitter;
        }

        [SerializeField] private List<SfxEntry> m_Entries = new();

        public bool TryGet(SfxId id, out SfxEntry entry)
        {
            for (int entryIndex = 0; entryIndex < m_Entries.Count; entryIndex++)
            {
                if (m_Entries[entryIndex].Id == id)
                {
                    entry = m_Entries[entryIndex];
                    return true;
                }
            }

            entry = null;
            return false;
        }
    }
}
