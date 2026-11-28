namespace GhostPalsSort.Logic.Session
{
    public readonly struct TapResult
    {
        public const int k_NoTube = -1;

        public readonly TapResultKind Kind;
        public readonly int SourceTube;
        public readonly int TargetTube;

        public TapResult(TapResultKind kind, int sourceTube, int targetTube)
        {
            Kind = kind;
            SourceTube = sourceTube;
            TargetTube = targetTube;
        }

        public static TapResult None()
        {
            return new TapResult(TapResultKind.None, k_NoTube, k_NoTube);
        }

        public static TapResult Lifted(int tube)
        {
            return new TapResult(TapResultKind.Lifted, tube, k_NoTube);
        }

        public static TapResult Dropped(int tube)
        {
            return new TapResult(TapResultKind.Dropped, tube, k_NoTube);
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
