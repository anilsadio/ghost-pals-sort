namespace GhostPalsSort.Presentation.Layout
{
    public readonly struct LayoutMetrics
    {
        public const float k_DefaultGiverWidthRatio = 1.15f;
        public const float k_DefaultGiverSlotY = 0.5f;
        public const float k_DefaultGiverSpawnZ = 0.3f;

        public readonly float TubeWidth;
        public readonly float SlotHeight;
        public readonly float BaseHeight;
        public readonly float RimHeight;
        public readonly float HoverHeadroom;
        public readonly float GiverWidthRatio;
        public readonly float GiverSlotY;

        // Board-local z a giver Pal starts at: behind the arch, so it steps out of the opening.
        public readonly float GiverSpawnZ;

        public LayoutMetrics(float tubeWidth, float slotHeight, float baseHeight, float rimHeight, float hoverHeadroom,
            float giverWidthRatio = k_DefaultGiverWidthRatio, float giverSlotY = k_DefaultGiverSlotY,
            float giverSpawnZ = k_DefaultGiverSpawnZ)
        {
            TubeWidth = tubeWidth;
            SlotHeight = slotHeight;
            BaseHeight = baseHeight;
            RimHeight = rimHeight;
            HoverHeadroom = hoverHeadroom;
            GiverWidthRatio = giverWidthRatio;
            GiverSlotY = giverSlotY;
            GiverSpawnZ = giverSpawnZ;
        }
    }
}
