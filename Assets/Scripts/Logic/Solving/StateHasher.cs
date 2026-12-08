using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules.Tube;

namespace GhostPalsSort.Logic.Solving
{
    // FNV-1a over the true board state. Tubes whose position cannot matter are hashed position-free and sorted,
    // so boards that differ only by swapping such tubes fold into one visited state.
    internal sealed class StateHasher
    {
        private const ulong k_Offset = 14695981039346656037UL;
        private const ulong k_Prime = 1099511628211UL;

        private readonly ulong[] m_Folded;

        public StateHasher(int maxTubes)
        {
            if (maxTubes <= 0)
            {
                throw new ArgumentException("Hasher needs at least one tube", nameof(maxTubes));
            }

            m_Folded = new ulong[maxTubes];
        }

        public ulong Hash(BoardModel board)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            ulong hash = k_Offset;
            int foldedCount = 0;
            for (int tubeIndex = 0; tubeIndex < board.TubeCount; tubeIndex++)
            {
                TubeModel tube = board.GetTube(tubeIndex);
                if (IsInterchangeable(tube))
                {
                    m_Folded[foldedCount] = HashTube(tube, 0);
                    foldedCount++;
                }
                else
                {
                    hash = Mix(hash, HashTube(tube, tubeIndex + 1));
                }
            }

            Array.Sort(m_Folded, 0, foldedCount);
            for (int index = 0; index < foldedCount; index++)
            {
                hash = Mix(hash, m_Folded[index]);
            }

            return Mix(hash, (ulong)foldedCount);
        }

        // Uncovered tubes that lock on any single color behave the same wherever they stand. Bound tubes, reserves,
        // givers and still-covered tubes keep their position in the hash.
        private static bool IsInterchangeable(TubeModel tube)
        {
            return tube.Lock == AnyColorLock.Instance && !tube.IsCovered;
        }

        private static ulong HashTube(TubeModel tube, int position)
        {
            ulong hash = Mix(k_Offset, (ulong)position);
            hash = Mix(hash, (ulong)tube.Capacity);
            ulong flags = (tube.IsCovered ? 1UL : 0UL) | (tube.IsLocked ? 2UL : 0UL) | (tube.IsClosed ? 4UL : 0UL);
            hash = Mix(hash, flags);
            hash = Mix(hash, (ulong)(tube.Feed == null ? 0 : tube.Feed.Head));
            hash = Mix(hash, (ulong)tube.Count);
            for (int slot = 0; slot < tube.Count; slot++)
            {
                Pal pal = tube.PeekAt(slot);
                hash = Mix(hash, (ulong)pal.Color | (pal.IsHidden ? (ulong)PalColors.k_TableSize : 0UL));
            }

            return hash;
        }

        private static ulong Mix(ulong hash, ulong value)
        {
            for (int byteIndex = 0; byteIndex < 8; byteIndex++)
            {
                hash ^= (value >> (byteIndex * 8)) & 0xFFUL;
                hash *= k_Prime;
            }

            return hash;
        }
    }
}
