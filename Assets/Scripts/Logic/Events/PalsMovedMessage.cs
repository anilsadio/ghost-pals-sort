namespace GhostPalsSort.Logic.Events
{
    public readonly struct PalsMovedMessage
    {
        public readonly int FromTube;
        public readonly int ToTube;
        public readonly int MovedCount;
        public readonly int ReturnedCount;
        public readonly bool IsUndo;

        public PalsMovedMessage(int fromTube, int toTube, int movedCount, int returnedCount, bool isUndo)
        {
            FromTube = fromTube;
            ToTube = toTube;
            MovedCount = movedCount;
            ReturnedCount = returnedCount;
            IsUndo = isUndo;
        }
    }
}
