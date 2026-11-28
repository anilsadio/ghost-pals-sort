using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules
{
    public readonly struct TopGroup
    {
        public static readonly TopGroup None = new TopGroup(-1, PalColor.None, 0);

        public readonly int TubeId;
        public readonly PalColor Color;
        public readonly int Count;

        public TopGroup(int tubeId, PalColor color, int count)
        {
            TubeId = tubeId;
            Color = color;
            Count = count;
        }

        public bool IsValid => Count > 0;
    }
}
