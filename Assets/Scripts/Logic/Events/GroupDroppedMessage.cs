namespace GhostPalsSort.Logic.Events
{
    public readonly struct GroupDroppedMessage
    {
        public readonly int TubeId;
        public readonly int Count;

        public GroupDroppedMessage(int tubeId, int count)
        {
            TubeId = tubeId;
            Count = count;
        }
    }
}
