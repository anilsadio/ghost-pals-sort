using System.Collections.Generic;

namespace GhostPalsSort.Logic.Services
{
    public interface IRewardSummary
    {
        IReadOnlyList<LevelRewardLine> Pending { get; }

        void ClearPending();
    }
}
