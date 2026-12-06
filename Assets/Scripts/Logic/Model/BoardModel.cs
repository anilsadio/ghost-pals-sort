using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Session;

namespace GhostPalsSort.Logic.Model
{
    public sealed class BoardModel : IBoardReader
    {
        private readonly TubeModel[] m_Tubes;
        private readonly IReadOnlyList<ShelfData> m_Shelves;
        private int[] m_ColorTotals;

        public BoardModel(int maxTubes, int targetCapacity, float extraTubeSpotX, float extraTubeSpotY, IReadOnlyList<ShelfData> shelves,
            float tubeScale = 1f)
        {
            TubeScale = tubeScale > 0f ? tubeScale : 1f;
            if (maxTubes <= 0)
            {
                throw new ArgumentException("Board needs at least one tube slot", nameof(maxTubes));
            }

            m_Tubes = new TubeModel[maxTubes];
            m_Shelves = shelves ?? Array.Empty<ShelfData>();
            TargetCapacity = targetCapacity;
            ExtraTubeSpotX = extraTubeSpotX;
            ExtraTubeSpotY = extraTubeSpotY;
        }

        public int TubeCount { get; private set; }
        public int TargetCapacity { get; }
        public float ExtraTubeSpotX { get; }
        public float ExtraTubeSpotY { get; }
        public int ColorCount { get; internal set; }
        public int LockedColorCount { get; internal set; }
        public bool ExtraTubeUsed { get; internal set; }
        public int ShelfCount => m_Shelves.Count;
        public float TubeScale { get; }

        internal BoardModel Clone()
        {
            var copy = new BoardModel(m_Tubes.Length, TargetCapacity, ExtraTubeSpotX, ExtraTubeSpotY, m_Shelves, TubeScale);
            for (int tubeIndex = 0; tubeIndex < TubeCount; tubeIndex++)
            {
                copy.AddTube(m_Tubes[tubeIndex].Clone());
            }

            copy.ColorCount = ColorCount;
            copy.m_ColorTotals = m_ColorTotals;
            copy.LockedColorCount = LockedColorCount;
            copy.ExtraTubeUsed = ExtraTubeUsed;
            return copy;
        }

        internal void CopyStateFrom(BoardModel source)
        {
            for (int tubeIndex = 0; tubeIndex < TubeCount; tubeIndex++)
            {
                m_Tubes[tubeIndex].CopyStateFrom(source.m_Tubes[tubeIndex]);
            }

            LockedColorCount = source.LockedColorCount;
            ExtraTubeUsed = source.ExtraTubeUsed;
        }

        public TubeModel GetTube(int tubeId)
        {
            if (tubeId < 0 || tubeId >= TubeCount)
            {
                throw new ArgumentOutOfRangeException(nameof(tubeId));
            }

            return m_Tubes[tubeId];
        }

        public bool HasColorTube(PalColor color)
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

        public TubeKind GetKind(int tubeId)
        {
            return GetTube(tubeId).Kind;
        }

        public int GetCapacity(int tubeId)
        {
            return GetTube(tubeId).Capacity;
        }

        public int GetCount(int tubeId)
        {
            return GetTube(tubeId).Count;
        }

        public Pal GetPal(int tubeId, int slot)
        {
            TubeModel tube = GetTube(tubeId);
            Pal pal = tube.PeekAt(slot);
            if (pal.IsHidden || tube.IsCovered)
            {
                return new Pal(pal.PalId, PalColor.Hidden, true);
            }

            return pal;
        }

        public bool IsLocked(int tubeId)
        {
            return GetTube(tubeId).IsLocked;
        }

        public bool IsCovered(int tubeId)
        {
            return GetTube(tubeId).IsCovered;
        }

        public bool IsClosed(int tubeId)
        {
            return GetTube(tubeId).IsClosed;
        }

        public PalColor GetBoundColor(int tubeId)
        {
            return GetTube(tubeId).BoundColor;
        }

        public PalColor GetCoverColor(int tubeId)
        {
            return GetTube(tubeId).CoverColor;
        }

        public int GetGiverRemaining(int tubeId)
        {
            return GetTube(tubeId).GiverRemaining;
        }

        public int GetVisibleSlots(int tubeId)
        {
            return GetTube(tubeId).VisibleSlots;
        }

        public float GetTubeX(int tubeId)
        {
            return GetTube(tubeId).X;
        }

        public float GetTubeY(int tubeId)
        {
            return GetTube(tubeId).Y;
        }

        public float GetShelfX(int index)
        {
            return m_Shelves[index].X;
        }

        public float GetShelfY(int index)
        {
            return m_Shelves[index].Y;
        }

        public float GetShelfWidthScale(int index)
        {
            return m_Shelves[index].WidthScale;
        }

        // Total Pals of a color in the level (tubes and giver queues); 0 when the board was not built from level data.
        public int GetColorTotal(PalColor color)
        {
            return m_ColorTotals == null ? 0 : m_ColorTotals[(int)color];
        }

        internal void SetColorTotals(int[] totals)
        {
            m_ColorTotals = totals;
        }
    }
}
