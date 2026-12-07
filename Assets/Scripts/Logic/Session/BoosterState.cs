namespace GhostPalsSort.Logic.Session
{
    internal sealed class BoosterState
    {
        private bool m_HasEmitted;

        public bool Unlocked { get; private set; }
        public bool ExtraTubeUsed { get; private set; }
        public bool CanUndo { get; private set; }
        public bool CanExtraTube { get; private set; }

        public void Reset(bool unlocked)
        {
            Unlocked = unlocked;
            ExtraTubeUsed = false;
            CanUndo = false;
            CanExtraTube = unlocked;
            m_HasEmitted = false;
        }

        public void MarkExtraTubeUsed()
        {
            ExtraTubeUsed = true;
        }

        // Returns true when the availability differs from the last reported one (always true after Reset).
        public bool Refresh(int historyCount)
        {
            bool canUndo = Unlocked && historyCount > 0;
            bool canExtraTube = Unlocked && !ExtraTubeUsed;
            bool changed = !m_HasEmitted || canUndo != CanUndo || canExtraTube != CanExtraTube;
            CanUndo = canUndo;
            CanExtraTube = canExtraTube;
            m_HasEmitted = true;
            return changed;
        }
    }
}
