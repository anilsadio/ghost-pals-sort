using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules
{
    // Keeps the invariant "the top of an uncovered tube is never hidden" (GDD 5.7.1).
    internal static class MysteryReveal
    {
        public const int k_NoPal = -1;

        // Reveals a hidden top plus the hidden run directly below it that shares its color.
        // Returns the revealed top's PalId, or k_NoPal when nothing was hidden.
        public static int RevealTop(TubeModel tube, IGameEventSink sink)
        {
            if (tube.IsEmpty || tube.IsCovered || !tube.Top.IsHidden)
            {
                return k_NoPal;
            }

            int topSlot = tube.Count - 1;
            Pal top = Reveal(tube, topSlot, sink);
            for (int slot = topSlot - 1; slot >= 0; slot--)
            {
                Pal below = tube.PeekAt(slot);
                if (!below.IsHidden || below.Color != top.Color)
                {
                    break;
                }

                Reveal(tube, slot, sink);
            }

            return top.PalId;
        }

        public static void RevealAll(TubeModel tube, IGameEventSink sink)
        {
            for (int slot = 0; slot < tube.Count; slot++)
            {
                if (tube.PeekAt(slot).IsHidden)
                {
                    Reveal(tube, slot, sink);
                }
            }
        }

        private static Pal Reveal(TubeModel tube, int slot, IGameEventSink sink)
        {
            Pal revealed = tube.RevealAt(slot);
            sink.OnPalRevealed(new PalRevealedMessage(tube.Id, revealed.PalId, revealed.Color));
            return revealed;
        }
    }
}
