using System.Collections.Generic;
using UnityEngine;

namespace GhostPalsSort.Config.Levels
{
    [CreateAssetMenu(menuName = "GhostPalsSort/LevelSequence", fileName = "LevelSequence")]
    public sealed class LevelSequence : ScriptableObject
    {
        [SerializeField] private List<LevelDefinition> m_Levels = new();

        public int Count => m_Levels.Count;

        public LevelDefinition Get(int index)
        {
            return m_Levels[index];
        }
    }
}
