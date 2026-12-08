using System.Collections.Generic;

namespace GhostPalsSort.Logic.Services
{
    public interface ILevelRewardTable
    {
        /// <summary>Exact match on the roster slot (0-based); no row means no reward.</summary>
        bool TryGet(int rosterSlot, out IReadOnlyList<LevelRewardLine> lines);
    }
}
