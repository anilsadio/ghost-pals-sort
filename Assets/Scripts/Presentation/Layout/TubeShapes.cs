using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Presentation.Layout
{
    public static class TubeShapes
    {
        // The only TubeKind -> shape switch in Presentation: geometry and body parts are asked of the shape.
        public static ITubeShape For(TubeKind kind)
        {
            return kind == TubeKind.Giver ? GiverArchShape.Instance : StandardTubeShape.Instance;
        }
    }
}
