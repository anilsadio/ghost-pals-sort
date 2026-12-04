namespace GhostPalsSort.Logic.Events
{
    public readonly struct BoosterStateChangedMessage
    {
        public readonly bool CanUndo;
        public readonly bool CanExtraTube;
        public readonly bool Unlocked;

        public BoosterStateChangedMessage(bool canUndo, bool canExtraTube, bool unlocked = true)
        {
            CanUndo = canUndo;
            CanExtraTube = canExtraTube;
            Unlocked = unlocked;
        }
    }
}
