using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Session
{
    internal readonly struct TapResult
    {
        public static readonly TapResult None = new TapResult(TapResultKind.None, TubeIds.k_NoTube, TubeIds.k_NoTube);

        public readonly TapResultKind Kind;
        public readonly int SourceTube;
        public readonly int TargetTube;

        public TapResult(TapResultKind kind, int sourceTube, int targetTube)
        {
            Kind = kind;
            SourceTube = sourceTube;
            TargetTube = targetTube;
        }

        public static TapResult Lifted(int tube)
        {
            return new TapResult(TapResultKind.Lifted, tube, TubeIds.k_NoTube);
        }

        public static TapResult Dropped(int tube)
        {
            return new TapResult(TapResultKind.Dropped, tube, TubeIds.k_NoTube);
        }

        public static TapResult Switched(int fromTube, int toTube)
        {
            return new TapResult(TapResultKind.Switched, fromTube, toTube);
        }

        public static TapResult MoveRequested(int sourceTube, int targetTube)
        {
            return new TapResult(TapResultKind.MoveRequested, sourceTube, targetTube);
        }
    }
}
