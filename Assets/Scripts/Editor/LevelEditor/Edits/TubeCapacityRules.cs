using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Validation;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // What capacity each tube kind may have in the editor, from the same limits the validator enforces.
    public static class TubeCapacityRules
    {
        private const int k_MinOtherCapacity = 1;

        public static int Min(TubeKind kind)
        {
            return kind == TubeKind.Target ? LevelValidator.k_MinTargetCapacity : k_MinOtherCapacity;
        }

        public static int Max(TubeKind kind)
        {
            return kind switch
            {
                TubeKind.Target => LevelValidator.k_MaxTargetCapacity,
                TubeKind.Reserve => LevelValidator.k_MaxReserveCapacity,
                _ => LevelValidator.k_MaxGiverSlots
            };
        }

        public static int Clamp(TubeKind kind, int capacity)
        {
            return Mathf.Clamp(capacity, Min(kind), Max(kind));
        }

        // A new tube: targets take the Extra tube capacity, every other kind starts at one slot.
        public static int ForNewTube(TubeKind kind, int extraTubeCapacity)
        {
            return kind == TubeKind.Target ? Clamp(kind, extraTubeCapacity) : k_MinOtherCapacity;
        }

        // The capacity a tube gets when its kind changes: targets start at the Extra tube capacity, a tube that becomes a giver shows one
        // ghost, a giver's queue is kept whole (no Pal is dropped) unless the tube becomes a target, and the result stays
        // within the new kind's range.
        public static int ForKindChange(TubeKind previous, TubeKind kind, int currentCapacity, int extraTubeCapacity, int giverQueueCount)
        {
            if (kind == TubeKind.Giver && previous != TubeKind.Giver)
            {
                // A new giver shows one ghost; the designer makes it taller on purpose.
                return LevelValidator.k_MinGiverSlots;
            }

            int capacity = kind == TubeKind.Target ? extraTubeCapacity : currentCapacity;
            if (previous == TubeKind.Giver && kind != TubeKind.Target)
            {
                capacity = Mathf.Max(capacity, giverQueueCount);
            }

            return Clamp(kind, capacity);
        }
    }
}
