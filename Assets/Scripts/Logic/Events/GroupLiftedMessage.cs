namespace GhostPalsSort.Logic.Events
{
    public readonly struct GroupLiftedMessage
    {
        public readonly int TubeId;
        public readonly int Count;

        public GroupLiftedMessage(int tubeId, int count)
        {
            TubeId = tubeId;
            Count = count;
        }
    }
}
