using System;

namespace GhostPalsSort.Logic.Model
{
    internal sealed class BoardModel
    {
        public const int k_MaxPlaceableRest = 63;

        private readonly TubeModel[] m_Tubes;

        // Pals per color over the whole level (contents, Mystery Pals and giver queues). Never changes after the
        // build, so clones share the array.
        private int[] m_ColorTotals;

        public BoardModel(
            int maxTubes,
            int[] colorTotals,
            int extraTubeCapacity)
        {
            if (maxTubes <= 0)
            {
                throw new ArgumentException("Board needs at least one tube slot", nameof(maxTubes));
            }

            if (colorTotals == null || colorTotals.Length != PalColors.k_TableSize)
            {
                throw new ArgumentException("Color totals need one slot per color", nameof(colorTotals));
            }

            m_Tubes = new TubeModel[maxTubes];
            m_ColorTotals = colorTotals;
            ColorCount = CountColors(colorTotals);
            ExtraTubeCapacity = extraTubeCapacity;
        }

        public int TubeCount { get; private set; }
        public int ColorCount { get; }
        public int ExtraTubeCapacity { get; }
        public int LockedColorCount { get; private set; }

        public bool IsSolved => LockedColorCount == ColorCount;

        public TubeModel GetTube(int tubeId)
        {
            if (tubeId < 0 || tubeId >= TubeCount)
            {
                throw new ArgumentOutOfRangeException(nameof(tubeId));
            }

            return m_Tubes[tubeId];
        }

        public int ColorTotal(PalColor color)
        {
            return m_ColorTotals[(int)color];
        }

        // Pals of the color already standing in locked tubes (a locked tube holds one color).
        public int LockedPalsOf(PalColor color)
        {
            int locked = 0;
            for (int tubeIndex = 0; tubeIndex < TubeCount; tubeIndex++)
            {
                TubeModel tube = m_Tubes[tubeIndex];
                if (tube.IsLocked && !tube.IsEmpty && tube.PeekAt(0).Color == color)
                {
                    locked += tube.Count;
                }
            }

            return locked;
        }

        // Every Pal of the color stands in locked tubes.
        public bool IsColorLocked(PalColor color)
        {
            int total = m_ColorTotals[(int)color];
            return total > 0 && LockedPalsOf(color) == total;
        }

        // Whether the tube, holding extraCount more Pals of the color than now, may lock without stranding the rest:
        // the color's Pals not yet locked and not in this tube must be none, or must exactly fill some set of other
        // unlocked tubes that accept the color (their current contents ignored). Zero-alloc subset sum over a bitset
        // of reachable totals; a rest above k_MaxPlaceableRest is never placeable (the validator caps color totals).
        public bool CanPlaceRest(PalColor color, TubeModel tube, int extraCount)
        {
            int rest = m_ColorTotals[(int)color] - LockedPalsOf(color) - tube.Count - extraCount;
            if (rest <= 0)
            {
                return rest == 0;
            }

            if (rest > k_MaxPlaceableRest)
            {
                return false;
            }

            bool hasBoundTube = HasBoundTubeFor(color);
            ulong reachable = 1UL;
            for (int tubeIndex = 0; tubeIndex < TubeCount; tubeIndex++)
            {
                TubeModel other = m_Tubes[tubeIndex];
                if (other == tube || other.IsLocked || other.Capacity > k_MaxPlaceableRest || !other.Lock.Accepts(other, color, hasBoundTube))
                {
                    continue;
                }

                reachable |= reachable << other.Capacity;
            }

            return (reachable & (1UL << rest)) != 0;
        }

        public bool HasBoundTubeFor(PalColor color)
        {
            for (int tubeIndex = 0; tubeIndex < TubeCount; tubeIndex++)
            {
                if (m_Tubes[tubeIndex].BoundColor == color)
                {
                    return true;
                }
            }

            return false;
        }

        internal BoardModel Clone()
        {
            var copy = new BoardModel(m_Tubes.Length, m_ColorTotals, ExtraTubeCapacity);
            for (int tubeIndex = 0; tubeIndex < TubeCount; tubeIndex++)
            {
                copy.AddTube(m_Tubes[tubeIndex].Clone());
            }

            copy.LockedColorCount = LockedColorCount;
            return copy;
        }

        internal void CopyStateFrom(BoardModel source)
        {
            for (int tubeIndex = 0; tubeIndex < TubeCount; tubeIndex++)
            {
                m_Tubes[tubeIndex].CopyStateFrom(source.m_Tubes[tubeIndex]);
            }

            m_ColorTotals = source.m_ColorTotals;
            LockedColorCount = source.LockedColorCount;
        }

        internal void AddTube(TubeModel tube)
        {
            if (tube == null)
            {
                throw new ArgumentNullException(nameof(tube));
            }

            if (TubeCount >= m_Tubes.Length)
            {
                throw new InvalidOperationException("Board is full");
            }

            m_Tubes[TubeCount] = tube;
            TubeCount++;
        }

        internal void AddLockedColor()
        {
            LockedColorCount++;
        }

        private static int CountColors(int[] colorTotals)
        {
            int count = 0;
            for (int colorIndex = 0; colorIndex < PalColors.Playable.Count; colorIndex++)
            {
                if (colorTotals[(int)PalColors.Playable[colorIndex]] > 0)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
