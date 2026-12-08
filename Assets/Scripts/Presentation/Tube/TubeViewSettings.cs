using GhostPalsSort.Config;
using GhostPalsSort.Presentation.Layout;

namespace GhostPalsSort.Presentation.Tube
{
    // Everything a TubeView needs from config, read once per level so tubes never touch the config assets.
    public readonly struct TubeViewSettings
    {
        public readonly LayoutMetrics Metrics;
        public readonly float FrontZ;
        public readonly float LabelFrontZ;
        public readonly float LabelWidthRatio;
        public readonly float LabelRibbonBaseFraction;
        public readonly float GiverBackZ;
        public readonly float ClothTopOverhang;
        public readonly float CapWidthRatio;
        public readonly float CapDropHeight;
        public readonly float CapSeatDepth;
        public readonly float CapDropDuration;
        public readonly float CapLandSquash;
        public readonly float TubeSquish;
        public readonly float TubeSquishDuration;
        public readonly float CoverLiftDistance;
        public readonly float CoverLiftDuration;

        public TubeViewSettings(BoardLayoutConfig layout, MotionConfig motion)
        {
            Metrics = layout.ToMetrics();
            FrontZ = layout.TubeFrontZ;
            LabelFrontZ = layout.LabelFrontZ;
            LabelWidthRatio = layout.LabelWidthRatio;
            LabelRibbonBaseFraction = layout.LabelRibbonBaseFraction;
            GiverBackZ = layout.GiverBackZ;
            ClothTopOverhang = layout.ClothTopOverhang;
            CapWidthRatio = layout.CapWidthRatio;
            CapDropHeight = layout.CapDropHeight;
            CoverLiftDistance = layout.CoverLiftDistance;
            CapSeatDepth = layout.CapSeatDepth;
            CapDropDuration = motion.CapDropDuration;
            CapLandSquash = motion.CapLandSquash;
            TubeSquish = motion.TubeSquish;
            TubeSquishDuration = motion.TubeSquishDuration;
            CoverLiftDuration = motion.CoverLiftDuration;
        }

        // Labels, the cap and the cloth are drawn in front of the glass.
        public float PartsZ => -(FrontZ + LabelFrontZ);
    }
}
