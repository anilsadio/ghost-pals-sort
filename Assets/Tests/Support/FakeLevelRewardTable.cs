using System.Collections.Generic;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.Tests.Support
{
    public sealed class FakeLevelRewardTable : ILevelRewardTable
    {
        private readonly Dictionary<int, LevelRewardLine[]> m_Rows = new();

        public FakeLevelRewardTable With(int rosterSlot, params LevelRewardLine[] lines)
        {
            m_Rows[rosterSlot] = lines;
            return this;
        }

        public bool TryGet(int rosterSlot, out IReadOnlyList<LevelRewardLine> lines)
        {
            if (m_Rows.TryGetValue(rosterSlot, out LevelRewardLine[] found))
            {
                lines = found;
                return true;
            }

            lines = null;
            return false;
        }
    }
}
