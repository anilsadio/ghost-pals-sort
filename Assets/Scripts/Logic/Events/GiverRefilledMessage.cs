namespace GhostPalsSort.Logic.Events
{
    public readonly struct GiverRefilledMessage
    {
        public readonly int TubeId;
        public readonly int Count;
        public readonly int Remaining;

        public GiverRefilledMessage(int tubeId, int count, int remaining)
        {
            TubeId = tubeId;
            Count = count;
            Remaining = remaining;
        }
    }
}
