using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Events
{
    public readonly struct TubeLockedMessage
    {
        public readonly int TubeId;
        public readonly PalColor Color;

        public TubeLockedMessage(int tubeId, PalColor color)
        {
            TubeId = tubeId;
            Color = color;
        }
    }
}
