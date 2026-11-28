using System;
using UnityEngine;

namespace GhostPalsSort.Presentation.Layout
{
    public static class BoardLayout
    {
        public static float TubeHeight(int capacity, float slotHeight, float baseHeight, float rimHeight)
        {
            return baseHeight + Mathf.Max(0, capacity) * slotHeight + rimHeight;
        }

        public static Rect TubeBounds(Vector2 position, int capacity, LayoutMetrics metrics)
        {
            float height = TubeHeight(capacity, metrics.SlotHeight, metrics.BaseHeight, metrics.RimHeight) + metrics.HoverHeadroom;
            return new Rect(position.x - metrics.TubeWidth * 0.5f, position.y, metrics.TubeWidth, height);
        }

        public static Rect BoardBounds(ReadOnlySpan<Vector2> positions, ReadOnlySpan<int> capacities, LayoutMetrics metrics)
        {
            int count = Mathf.Min(positions.Length, capacities.Length);
            if (count == 0)
            {
                return Rect.zero;
            }

            Rect first = TubeBounds(positions[0], capacities[0], metrics);
            float minX = first.xMin;
            float minY = first.yMin;
            float maxX = first.xMax;
            float maxY = first.yMax;
            for (int tubeIndex = 1; tubeIndex < count; tubeIndex++)
            {
                Rect bounds = TubeBounds(positions[tubeIndex], capacities[tubeIndex], metrics);
                minX = Mathf.Min(minX, bounds.xMin);
                minY = Mathf.Min(minY, bounds.yMin);
                maxX = Mathf.Max(maxX, bounds.xMax);
                maxY = Mathf.Max(maxY, bounds.yMax);
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        public static FitResult Fit(Rect boardBounds, Rect safeWorldRect, float hudTop, float hudBottom, float maxScale)
        {
            float availableWidth = safeWorldRect.width;
            float availableHeight = safeWorldRect.height - Mathf.Max(0f, hudTop) - Mathf.Max(0f, hudBottom);
            if (boardBounds.width <= 0f || boardBounds.height <= 0f || availableWidth <= 0f || availableHeight <= 0f)
            {
                return new FitResult(1f, Vector2.zero);
            }

            float scale = Mathf.Min(availableWidth / boardBounds.width, availableHeight / boardBounds.height);
            if (maxScale > 0f)
            {
                scale = Mathf.Min(scale, maxScale);
            }

            float centerX = safeWorldRect.center.x;
            float centerY = safeWorldRect.yMin + Mathf.Max(0f, hudBottom) + availableHeight * 0.5f;
            Vector2 offset = new Vector2(centerX, centerY) - boardBounds.center * scale;
            return new FitResult(scale, offset);
        }
    }
}
