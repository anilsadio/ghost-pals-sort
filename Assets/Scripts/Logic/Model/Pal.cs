namespace GhostPalsSort.Logic.Model
{
    public readonly struct Pal
    {
        public readonly int PalId;
        public readonly PalColor Color;
        public readonly bool IsHidden;

        public Pal(int palId, PalColor color, bool isHidden)
        {
            PalId = palId;
            Color = color;
            IsHidden = isHidden;
        }

        public Pal WithRevealed()
        {
            return new Pal(PalId, Color, false);
        }
    }
}
