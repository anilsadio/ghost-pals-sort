namespace GhostPalsSort.Logic.Events
{
    public readonly struct CoverOpenedMessage
    {
        public readonly int TubeId;

        public CoverOpenedMessage(int tubeId)
        {
            TubeId = tubeId;
        }
    }
}
