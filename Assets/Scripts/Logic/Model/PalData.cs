namespace GhostPalsSort.Logic.Model
{
    public readonly struct PalData
    {
        public readonly PalColor Color;
        public readonly bool IsMystery;

        public PalData(PalColor color, bool isMystery)
        {
            Color = color;
            IsMystery = isMystery;
        }
    }
}
