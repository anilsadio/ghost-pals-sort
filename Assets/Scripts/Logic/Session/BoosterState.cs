namespace GhostPalsSort.Logic.Session
{
    public sealed class BoosterState
    {
        private bool m_HasEmitted;

        public bool Unlocked { get; private set; } = true;
        public bool CanUndo { get; private set; }
        public bool CanExtraTube { get; private set; }

        public void Reset(bool unlocked = true)
        {
            Unlocked = unlocked;
            CanUndo = false;
            CanExtraTube = unlocked;
            m_HasEmitted = false;
        }

        public bool Refresh(int historyCount, bool extraTubeUsed)
        {
            bool canUndo = Unlocked && historyCount > 0;
            bool canExtraTube = Unlocked && !extraTubeUsed;
            bool changed = !m_HasEmitted || canUndo != CanUndo || canExtraTube != CanExtraTube;
            CanUndo = canUndo;
            CanExtraTube = canExtraTube;
            m_HasEmitted = true;
            return changed;
        }
    }
}
