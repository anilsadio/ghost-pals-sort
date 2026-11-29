using System;
using System.Collections.Generic;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Editor.Tools
{
    public static class LevelLayout
    {
        private const float k_TubeSpacing = 1.5f;
        private const float k_SlotHeight = 0.55f;
        private const float k_RowGap = 2.2f;
        private const int k_DefaultPerRow = 5;
        private const int k_WidePerRow = 6;
        private const int k_WideThreshold = 10;
        private const int k_ExtraMarker = -1;

        public static LevelData Apply(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var targets = new List<int>();
            var others = new List<int>();
            for (int tubeIndex = 0; tubeIndex < level.Tubes.Count; tubeIndex++)
            {
                (level.Tubes[tubeIndex].Kind == TubeKind.Target ? targets : others).Add(tubeIndex);
            }

            var rows = new List<List<int>>();
            bool wide = level.TargetCapacity <= 4 && targets.Count > k_WideThreshold;
            AddRows(rows, targets, wide ? k_WidePerRow : k_DefaultPerRow);
            AddRows(rows, others, k_DefaultPerRow);
            AddExtraSpot(rows);

            var xs = new float[level.Tubes.Count];
            var ys = new float[level.Tubes.Count];
            PlaceRows(level, rows, xs, ys, out float extraX, out float extraY);

            var tubes = new List<TubeData>(level.Tubes.Count);
            for (int tubeIndex = 0; tubeIndex < level.Tubes.Count; tubeIndex++)
            {
                TubeData t = level.Tubes[tubeIndex];
                tubes.Add(new TubeData(t.Kind, t.Capacity, xs[tubeIndex], ys[tubeIndex], t.BoundColor, t.CoverColor, t.Contents, t.GiverVisibleSlots, t.GiverQueue));
            }

            return new LevelData(level.Id, level.TargetCapacity, tubes, extraX, extraY);
        }

        private static void AddRows(List<List<int>> rows, List<int> indices, int maxPerRow)
        {
            if (indices.Count == 0)
            {
                return;
            }

            int rowCount = (indices.Count + maxPerRow - 1) / maxPerRow;
            int perRow = (indices.Count + rowCount - 1) / rowCount;
            for (int start = 0; start < indices.Count; start += perRow)
            {
                int end = Math.Min(start + perRow, indices.Count);
                rows.Add(indices.GetRange(start, end - start));
            }
        }

        private static void AddExtraSpot(List<List<int>> rows)
        {
            List<int> last = rows[rows.Count - 1];
            if (last.Count < k_DefaultPerRow)
            {
                last.Add(k_ExtraMarker);
                return;
            }

            rows.Add(new List<int> { k_ExtraMarker });
        }

        private static void PlaceRows(LevelData level, List<List<int>> rows, float[] xs, float[] ys, out float extraX, out float extraY)
        {
            var rowY = new float[rows.Count];
            var rowCapacity = new int[rows.Count];
            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                rowCapacity[rowIndex] = RowCapacity(level, rows[rowIndex]);
                rowY[rowIndex] = rowIndex == 0 ? 0f : rowY[rowIndex - 1] - (rowCapacity[rowIndex] * k_SlotHeight + k_RowGap);
            }

            float top = rowY[0] + rowCapacity[0] * k_SlotHeight;
            float shift = -(top + rowY[rows.Count - 1]) * 0.5f;
            extraX = 0f;
            extraY = 0f;
            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                List<int> row = rows[rowIndex];
                for (int slot = 0; slot < row.Count; slot++)
                {
                    float x = (slot - (row.Count - 1) * 0.5f) * k_TubeSpacing;
                    float y = rowY[rowIndex] + shift;
                    if (row[slot] == k_ExtraMarker)
                    {
                        extraX = x;
                        extraY = y;
                        continue;
                    }

                    xs[row[slot]] = x;
                    ys[row[slot]] = y;
                }
            }
        }

        private static int RowCapacity(LevelData level, List<int> row)
        {
            int capacity = 1;
            for (int slot = 0; slot < row.Count; slot++)
            {
                int tubeCapacity = row[slot] == k_ExtraMarker ? level.TargetCapacity : level.Tubes[row[slot]].Capacity;
                capacity = Math.Max(capacity, tubeCapacity);
            }

            return capacity;
        }
    }
}
