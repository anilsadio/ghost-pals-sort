namespace GhostPalsSort.Logic.Session
{
    // Remembers whether the board had a valid move so NoMoves / MovesRestored are reported only on change.
    internal sealed class MoveAvailabilityTracker
    {
        public bool HasMoves { get; private set; } = true;

        public void Reset()
        {
            HasMoves = true;
        }

        public bool Update(bool hasMoves)
        {
            if (hasMoves == HasMoves)
            {
                return false;
            }

            HasMoves = hasMoves;
            return true;
        }
    }
}
