namespace GhostPalsSort.Logic.Events
{
    // UndoCount / ExtraTubesLeft are the player's stock of each booster. CanUndo / CanExtraTube say whether the action
    // applies right now (history to undo, extra tube not yet used this level) and do not depend on the stock.
    public readonly struct BoosterStateChangedMessage
    {
        public readonly bool Unlocked;
        public readonly int UndoCount;
        public readonly int ExtraTubesLeft;
        public readonly bool CanUndo;
        public readonly bool CanExtraTube;

        public BoosterStateChangedMessage(
            bool unlocked, int undoCount, int extraTubesLeft, bool canUndo, bool canExtraTube)
        {
            Unlocked = unlocked;
            UndoCount = undoCount;
            ExtraTubesLeft = extraTubesLeft;
            CanUndo = canUndo;
            CanExtraTube = canExtraTube;
        }
    }
}
