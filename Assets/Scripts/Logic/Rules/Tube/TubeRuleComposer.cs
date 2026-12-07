using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    internal static class TubeRuleComposer
    {
        public static TubeRules Compose(TubeData data)
        {
            return new TubeRules(ComposeAccess(data), ComposeLock(data), ComposeSupply(data));
        }

        public static TubeRules ComposeExtraTube()
        {
            return new TubeRules(OpenAccess.Instance, NeverLock.Instance, StaticStack.Instance);
        }

        private static IAccessRule ComposeAccess(TubeData data)
        {
            if (data.CoverColor != PalColor.None)
            {
                return CoveredAccess.Instance;
            }

            return OpenAccess.Instance;
        }

        private static ILockRule ComposeLock(TubeData data)
        {
            return data.Kind switch
            {
                TubeKind.Giver => NeverLock.Instance,
                TubeKind.Target when data.BoundColor != PalColor.None => BoundColorLock.Instance,
                TubeKind.Target => AnyColorLock.Instance,
                _ => NeverLock.Instance
            };
        }

        private static ISupplyRule ComposeSupply(TubeData data)
        {
            if (data.Kind == TubeKind.Giver)
            {
                return GiverQueue.Instance;
            }

            return StaticStack.Instance;
        }
    }
}
