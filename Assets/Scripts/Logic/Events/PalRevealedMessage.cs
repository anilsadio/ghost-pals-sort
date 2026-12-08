using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Events
{
    public readonly struct PalRevealedMessage
    {
        public readonly int TubeId;
        public readonly int PalId;
        public readonly PalColor Color;

        public PalRevealedMessage(int tubeId, int palId, PalColor color)
        {
            TubeId = tubeId;
            PalId = palId;
            Color = color;
        }
    }
}
