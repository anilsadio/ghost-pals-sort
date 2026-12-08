namespace GhostPalsSort.Logic.Model
{
    public readonly struct ShelfData
    {
        public readonly float X;
        public readonly float Y;

        // Stretch factor over the natural shelf width (1 = natural).
        public readonly float Width;

        public ShelfData(float x, float y, float width = 1f)
        {
            X = x;
            Y = y;
            Width = width;
        }
    }
}
