using System.Collections.Generic;
using GhostPalsSort.Logic.Flow;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Tests.Support;

namespace GhostPalsSort.App.Tests.Support
{
    /// <summary>A catalog of identical small levels; each index returns its own stable <see cref="LevelData"/> instance.</summary>
    public sealed class FakeLevelCatalog : ILevelCatalog
    {
        private const string k_Level = "cap=2 T2:RR|T2:";

        private readonly List<LevelData> m_Levels = new List<LevelData>();
        private readonly int m_FirstBoosterIndex;

        public FakeLevelCatalog(int count, int firstBoosterIndex)
        {
            for (int levelIndex = 0; levelIndex < count; levelIndex++)
            {
                m_Levels.Add(LevelDataFactory.Parse(k_Level));
            }

            m_FirstBoosterIndex = firstBoosterIndex;
        }

        public int Count => m_Levels.Count;

        public LevelData Get(int index)
        {
            return m_Levels[index];
        }

        public bool AreBoostersUnlocked(int index)
        {
            return index >= m_FirstBoosterIndex;
        }
    }
}
