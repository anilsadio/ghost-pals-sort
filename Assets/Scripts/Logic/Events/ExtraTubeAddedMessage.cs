namespace GhostPalsSort.Logic.Events
{
    public readonly struct ExtraTubeAddedMessage
    {
        public readonly int TubeId;

        public ExtraTubeAddedMessage(int tubeId)
        {
            TubeId = tubeId;
        }
    }
}
