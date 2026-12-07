using System;
using System.Collections.Generic;

namespace GhostPalsSort.Logic.Model
{
    internal sealed class BoardModel
    {
        private readonly TubeModel[] m_Tubes;

        public BoardModel(
            int maxTubes,
            int colorCount,
            int targetCapacity,
            float extraTubeSpotX,
            float extraTubeSpotY,
            IReadOnlyList<ShelfData> shelves)
        {
            if (maxTubes <= 0)
            {
                throw new ArgumentException("Board needs at least one tube slot", nameof(maxTubes));
            }

            m_Tubes = new TubeModel[maxTubes];
            ColorCount = colorCount;
            TargetCapacity = targetCapacity;
            ExtraTubeSpotX = extraTubeSpotX;
            ExtraTubeSpotY = extraTubeSpotY;
            Shelves = shelves ?? Array.Empty<ShelfData>();
        }

        public int TubeCount { get; private set; }
        public int ColorCount { get; }
        public int TargetCapacity { get; }
        public float ExtraTubeSpotX { get; }
        public float ExtraTubeSpotY { get; }
        public IReadOnlyList<ShelfData> Shelves { get; }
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
            var copy = new BoardModel(m_Tubes.Length, ColorCount, TargetCapacity, ExtraTubeSpotX, ExtraTubeSpotY, Shelves);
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
    }
}
