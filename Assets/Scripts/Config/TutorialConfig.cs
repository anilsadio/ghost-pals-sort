using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Tutorial;
using UnityEngine;

namespace GhostPalsSort.Config
{
    // The tutorial steps per level number (1-based, as the HUD shows it).
    [CreateAssetMenu(menuName = "GhostPalsSort/TutorialConfig", fileName = "TutorialConfig")]
    public sealed class TutorialConfig : ScriptableObject
    {
        [Serializable]
        public sealed class LevelEntry
        {
            [Min(1)] public int LevelNumber = 1;
            public TutorialStep[] Steps = Array.Empty<TutorialStep>();
        }

        [SerializeField] private List<LevelEntry> m_Levels = new List<LevelEntry>();

        [Tooltip("How far below the lowest tube's base the message sits, in canvas units.")]
        [SerializeField, Min(0f)] private float m_MessageDropBelowBoard = 200f;

        public float MessageDropBelowBoard => m_MessageDropBelowBoard;

        public bool TryGetSteps(int levelNumber, out IReadOnlyList<TutorialStep> steps)
        {
            for (int entryIndex = 0; entryIndex < m_Levels.Count; entryIndex++)
            {
                LevelEntry entry = m_Levels[entryIndex];
                if (entry != null && entry.LevelNumber == levelNumber && entry.Steps.Length > 0)
                {
                    steps = entry.Steps;
                    return true;
                }
            }

            steps = null;
            return false;
        }

        private void OnValidate()
        {
            for (int entryIndex = 0; entryIndex < m_Levels.Count; entryIndex++)
            {
                for (int otherIndex = entryIndex + 1; otherIndex < m_Levels.Count; otherIndex++)
                {
                    if (m_Levels[entryIndex] != null && m_Levels[otherIndex] != null
                        && m_Levels[entryIndex].LevelNumber == m_Levels[otherIndex].LevelNumber)
                    {
                        Debug.LogWarning($"TutorialConfig: level {m_Levels[entryIndex].LevelNumber} is listed twice.", this);
                    }
                }
            }
        }
    }
}
