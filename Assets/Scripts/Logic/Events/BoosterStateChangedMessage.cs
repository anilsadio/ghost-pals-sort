namespace GhostPalsSort.Logic.Events
{
    public readonly struct BoosterStateChangedMessage
    {
        public readonly bool Unlocked;
        public readonly int UndoCount;
        public readonly int ExtraTubesLeft;

        public BoosterStateChangedMessage(bool unlocked, int undoCount, int extraTubesLeft)
        {
            Unlocked = unlocked;
            UndoCount = undoCount;
            ExtraTubesLeft = extraTubesLeft;
        }

        public bool CanUndo => UndoCount > 0;
        public bool CanExtraTube => ExtraTubesLeft > 0;
    }
}
