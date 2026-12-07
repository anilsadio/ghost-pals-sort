using GhostPalsSort.Config;

namespace GhostPalsSort.Presentation.Layout
{
    public static class BoardLayoutConfigExtensions
    {
        public static LayoutMetrics ToMetrics(this BoardLayoutConfig layout)
        {
            return BoardLayout.Metrics(layout.TubeWidth, layout.SlotHeight, layout.TubeBaseHeight, layout.TubeRimHeight,
                layout.GiverWidthRatio, layout.GiverSlotY, layout.GiverBackZ + layout.GiverStepOutDepth);
        }
    }
}
