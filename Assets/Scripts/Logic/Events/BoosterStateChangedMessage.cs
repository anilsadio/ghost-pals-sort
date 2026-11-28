namespace GhostPalsSort.Logic.Events
{
    public readonly struct BoosterStateChangedMessage
    {
        public readonly bool CanUndo;
        public readonly bool CanExtraTube;

        public BoosterStateChangedMessage(bool canUndo, bool canExtraTube)
        {
            CanUndo = canUndo;
            CanExtraTube = canExtraTube;
        }
    }
}
