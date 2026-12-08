namespace GhostPalsSort.Logic.Session
{
    internal sealed class BoosterState
    {
        private bool m_HasEmitted;

        public bool Unlocked { get; private set; }
        public bool ExtraTubeUsed { get; private set; }
        public bool CanExtraTube { get; private set; }
        public int UndoCount { get; private set; }
        public bool CanUndo => UndoCount > 0;
        public int ExtraTubesLeft => CanExtraTube ? 1 : 0;

        public void Reset(bool unlocked)
        {
            Unlocked = unlocked;
            ExtraTubeUsed = false;
            CanExtraTube = unlocked;
            UndoCount = 0;
            m_HasEmitted = false;
        }

        public void MarkExtraTubeUsed()
        {
            ExtraTubeUsed = true;
        }

        // Returns true when the reported state differs from the last reported one (always true after Reset).
        public bool Refresh(int historyCount)
        {
            int undoCount = Unlocked ? historyCount : 0;
            bool canExtraTube = Unlocked && !ExtraTubeUsed;
            bool changed = !m_HasEmitted || undoCount != UndoCount || canExtraTube != CanExtraTube;
            UndoCount = undoCount;
            CanExtraTube = canExtraTube;
            m_HasEmitted = true;
            return changed;
        }
    }
}
