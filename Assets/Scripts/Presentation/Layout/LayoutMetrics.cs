namespace GhostPalsSort.Presentation.Layout
{
    public readonly struct LayoutMetrics
    {
        public readonly float TubeWidth;
        public readonly float SlotHeight;
        public readonly float BaseHeight;
        public readonly float RimHeight;
        public readonly float HoverHeadroom;

        public LayoutMetrics(float tubeWidth, float slotHeight, float baseHeight, float rimHeight, float hoverHeadroom)
        {
            TubeWidth = tubeWidth;
            SlotHeight = slotHeight;
            BaseHeight = baseHeight;
            RimHeight = rimHeight;
            HoverHeadroom = hoverHeadroom;
        }
    }
}
