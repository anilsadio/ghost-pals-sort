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
            [Tooltip("Which sound effect this entry plays.")]
            [SerializeField] private SfxId m_Id;
            [Tooltip("Variants of the sound; one is picked at random per play.")]
            [SerializeField] private AudioClip[] m_Clips;
            [Tooltip("Playback volume.")]
            [SerializeField, Range(0f, 1f)] private float m_Volume = 1f;
            [Tooltip("Random pitch offset (plus or minus) per play.")]
            [SerializeField, Range(0f, 0.5f)] private float m_PitchJitter;

            public SfxId Id => m_Id;
            public AudioClip[] Clips => m_Clips;
            public float Volume => m_Volume;
            public float PitchJitter => m_PitchJitter;
        }

        [Tooltip("Pooled AudioSources; the most sounds that can overlap before the oldest is reused.")]
        [SerializeField, Min(1)] private int m_SourcePoolSize = 8;
        [Tooltip("One entry per sound effect: clips (one is picked at random), volume and pitch jitter.")]
        [SerializeField] private List<SfxEntry> m_Entries = new();

        public int SourcePoolSize => m_SourcePoolSize;

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Only saved assets warn; transient instances (tests, tools) stay quiet.
            if (!UnityEditor.EditorUtility.IsPersistent(this))
            {
                return;
            }

            var seen = new HashSet<SfxId>();
            for (int entryIndex = 0; entryIndex < m_Entries.Count; entryIndex++)
            {
                if (!seen.Add(m_Entries[entryIndex].Id))
                {
                    Debug.LogWarning($"AudioConfig: duplicate entry for {m_Entries[entryIndex].Id} at index {entryIndex}; only the first is used.", this);
                }
            }
        }
#endif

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
