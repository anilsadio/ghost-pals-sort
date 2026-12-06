namespace GhostPalsSort.Logic.Model
{
    public readonly struct ShelfData
    {
        public readonly float X;
        public readonly float Y;

        // Width as a multiple of the standard shelf width (1 = one standard shelf). Wider shelves are drawn 9-sliced.
        public readonly float WidthScale;

        public ShelfData(float x, float y, float widthScale = 1f)
        {
            X = x;
            Y = y;
            WidthScale = widthScale > 0f ? widthScale : 1f;
        }
    }
}
