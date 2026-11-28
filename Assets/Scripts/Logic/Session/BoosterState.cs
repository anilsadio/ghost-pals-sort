namespace GhostPalsSort.Logic.Session
{
    public sealed class BoosterState
    {
        private bool m_HasEmitted;

        public bool CanUndo { get; private set; }
        public bool CanExtraTube { get; private set; }

        public void Reset()
        {
            CanUndo = false;
            CanExtraTube = true;
            m_HasEmitted = false;
        }

        public bool Refresh(int historyCount, bool extraTubeUsed)
        {
            bool canUndo = historyCount > 0;
            bool canExtraTube = !extraTubeUsed;
            bool changed = !m_HasEmitted || canUndo != CanUndo || canExtraTube != CanExtraTube;
            CanUndo = canUndo;
            CanExtraTube = canExtraTube;
            m_HasEmitted = true;
            return changed;
        }
    }
}
