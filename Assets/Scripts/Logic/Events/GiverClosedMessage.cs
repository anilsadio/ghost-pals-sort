namespace GhostPalsSort.Logic.Events
{
    public readonly struct GiverClosedMessage
    {
        public readonly int TubeId;

        public GiverClosedMessage(int tubeId)
        {
            TubeId = tubeId;
        }
    }
}
