using System;
using System.Collections.Generic;
using UnityEngine;

namespace GhostPalsSort.Config.Levels
{
    [CreateAssetMenu(menuName = "GhostPalsSort/LevelSequence", fileName = "LevelSequence")]
    public sealed class LevelSequence : ScriptableObject
    {
        [SerializeField] private List<LevelDefinition> m_Levels = new();
        [Tooltip("1-based level where Undo and Extra tube unlock. Earlier levels are onboarding and show no boosters.")]
        [SerializeField, Min(1)] private int m_BoosterUnlockLevel = 5;

        public int Count => m_Levels.Count;

        public bool AreBoostersUnlocked(int index)
        {
            return index + 1 >= m_BoosterUnlockLevel;
        }

        public LevelDefinition Get(int index)
        {
            if (index < 0 || index >= m_Levels.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, $"The level sequence has {m_Levels.Count} levels.");
            }

            return m_Levels[index];
        }
    }
}
