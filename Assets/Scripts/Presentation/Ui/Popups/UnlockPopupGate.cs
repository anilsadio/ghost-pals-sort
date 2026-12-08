using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    // Decides whether a started level shows a New Item Unlocked popup: only for a level with a milestone row,
    // and only the first time (taking it marks it seen, so restarts and replays stay quiet).
    public sealed class UnlockPopupGate
    {
        private readonly UnlockMilestoneConfig m_Config;
        private readonly IUnlockSeenStore m_Store;

        public UnlockPopupGate(UnlockMilestoneConfig config, IUnlockSeenStore store)
        {
            m_Config = config;
            m_Store = store;
        }

        public bool TryTake(int levelIndex, out UnlockMilestone milestone)
        {
            milestone = default;
            if (levelIndex < 0 || !m_Config.TryGetByLevelNumber(levelIndex + 1, out milestone))
            {
                return false;
            }

            if (m_Store.IsSeen(milestone.Id))
            {
                return false;
            }

            m_Store.MarkSeen(milestone.Id);
            return true;
        }
    }
}
