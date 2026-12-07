using System;
using UnityEngine;

namespace GhostPalsSort.Presentation.Layout
{
    public static class BoardLayout
    {
        // The board never grows past this, however few tubes there are.
        public const float k_MaxBoardScale = 1.25f;

        // Room above every tube for a lifted Pal, in slots.
        public const float k_HoverHeadroomSlots = 1.5f;

        // Hard cap on shelves per level: BoardView pool size and BoardFitter buffer.
        public const int k_MaxShelves = 16;

        // Shelf.png is 366x154 px; a shelf keeps that aspect whatever its width.
        public const float k_ShelfAspect = 154f / 366f;

        // PalGiver.png is 949x1147 px; the arch keeps that aspect whatever its width.
        public const float k_GiverAspect = 1147f / 949f;

        public static LayoutMetrics Metrics(float tubeWidth, float slotHeight, float baseHeight, float rimHeight,
            float giverWidthRatio = LayoutMetrics.k_DefaultGiverWidthRatio, float giverSlotY = LayoutMetrics.k_DefaultGiverSlotY)
        {
            return new LayoutMetrics(tubeWidth, slotHeight, baseHeight, rimHeight, slotHeight * k_HoverHeadroomSlots,
                giverWidthRatio, giverSlotY);
        }

        // The runtime board fit: side padding inside the safe area, HUD bands as fractions of its height, capped at
        // k_MaxBoardScale and floored at minScale (a floored board stays centered where the unfloored one would be).
        // Shared by BoardFitter and the level editor so the editor shows exactly what the game does.
        public static FitResult FitBoard(Rect boardBounds, Rect safeWorldRect, float sidePadding, float hudTopFraction,
            float hudBottomFraction, float minScale)
        {
            Rect padded = Rect.MinMaxRect(safeWorldRect.xMin + sidePadding, safeWorldRect.yMin,
                safeWorldRect.xMax - sidePadding, safeWorldRect.yMax);
            float hudTop = padded.height * hudTopFraction;
            float hudBottom = padded.height * hudBottomFraction;
            FitResult fit = Fit(boardBounds, padded, hudTop, hudBottom, k_MaxBoardScale);
            float scale = Mathf.Max(fit.Scale, minScale);
            Vector2 center = boardBounds.center;
            Vector2 safeCenter = fit.Offset + center * fit.Scale;
            return new FitResult(scale, safeCenter - center * scale);
        }

        public static float TubeHeight(int capacity, float slotHeight, float baseHeight, float rimHeight)
        {
            return baseHeight + Mathf.Max(0, capacity) * slotHeight + rimHeight;
        }

        public static Rect TubeBounds(Vector2 position, int capacity, LayoutMetrics metrics)
        {
            float height = TubeHeight(capacity, metrics.SlotHeight, metrics.BaseHeight, metrics.RimHeight) + metrics.HoverHeadroom;
            return new Rect(position.x - metrics.TubeWidth * 0.5f, position.y, metrics.TubeWidth, height);
        }

        public static float GiverWidth(LayoutMetrics metrics)
        {
            return metrics.TubeWidth * metrics.GiverWidthRatio;
        }

        // The arch sprite rect: bottom-center at the position, width = TubeWidth * GiverWidthRatio, aspect 949:1147.
        // No hover headroom; BoardBounds adds it above the arch.
        public static Rect GiverBounds(Vector2 position, LayoutMetrics metrics)
        {
            float width = GiverWidth(metrics);
            return new Rect(position.x - width * 0.5f, position.y, width, width * k_GiverAspect);
        }

        public static float ShelfWidth(LayoutMetrics metrics, float shelfWidthRatio)
        {
            return metrics.TubeWidth * shelfWidthRatio;
        }

        public static Rect ShelfBounds(Vector2 position, LayoutMetrics metrics, float shelfWidthRatio)
        {
            float width = ShelfWidth(metrics, shelfWidthRatio);
            float height = width * k_ShelfAspect;
            return new Rect(position.x - width * 0.5f, position.y - height, width, height);
        }

        public static Rect BoardBounds(ReadOnlySpan<Vector2> positions, ReadOnlySpan<int> capacities, LayoutMetrics metrics,
            ReadOnlySpan<Vector2> shelfPositions, float shelfWidthRatio)
        {
            return BoardBounds(positions, capacities, ReadOnlySpan<bool>.Empty, metrics, shelfPositions, shelfWidthRatio);
        }

        public static Rect BoardBounds(ReadOnlySpan<Vector2> positions, ReadOnlySpan<int> capacities, ReadOnlySpan<bool> isGiver,
            LayoutMetrics metrics, ReadOnlySpan<Vector2> shelfPositions, float shelfWidthRatio)
        {
            Rect bounds = BoardBounds(positions, capacities, isGiver, metrics);
            if (Mathf.Min(positions.Length, capacities.Length) == 0)
            {
                return bounds;
            }

            float minX = bounds.xMin;
            float minY = bounds.yMin;
            float maxX = bounds.xMax;
            float maxY = bounds.yMax;
            for (int shelfIndex = 0; shelfIndex < shelfPositions.Length; shelfIndex++)
            {
                Rect shelf = ShelfBounds(shelfPositions[shelfIndex], metrics, shelfWidthRatio);
                minX = Mathf.Min(minX, shelf.xMin);
                minY = Mathf.Min(minY, shelf.yMin);
                maxX = Mathf.Max(maxX, shelf.xMax);
                maxY = Mathf.Max(maxY, shelf.yMax);
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        public static Rect BoardBounds(ReadOnlySpan<Vector2> positions, ReadOnlySpan<int> capacities, LayoutMetrics metrics)
        {
            return BoardBounds(positions, capacities, ReadOnlySpan<bool>.Empty, metrics);
        }

        // isGiver[i] true: tube i is measured by GiverBounds (plus hover headroom) instead of its tube rect.
        // A span shorter than the tube count counts the missing entries as not givers.
        public static Rect BoardBounds(ReadOnlySpan<Vector2> positions, ReadOnlySpan<int> capacities, ReadOnlySpan<bool> isGiver,
            LayoutMetrics metrics)
        {
            int count = Mathf.Min(positions.Length, capacities.Length);
            if (count == 0)
            {
                return Rect.zero;
            }

            Rect first = ObstacleAwareBounds(positions[0], capacities[0], isGiver.Length > 0 && isGiver[0], metrics);
            float minX = first.xMin;
            float minY = first.yMin;
            float maxX = first.xMax;
            float maxY = first.yMax;
            for (int tubeIndex = 1; tubeIndex < count; tubeIndex++)
            {
                bool giver = tubeIndex < isGiver.Length && isGiver[tubeIndex];
                Rect bounds = ObstacleAwareBounds(positions[tubeIndex], capacities[tubeIndex], giver, metrics);
                minX = Mathf.Min(minX, bounds.xMin);
                minY = Mathf.Min(minY, bounds.yMin);
                maxX = Mathf.Max(maxX, bounds.xMax);
                maxY = Mathf.Max(maxY, bounds.yMax);
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        private static Rect ObstacleAwareBounds(Vector2 position, int capacity, bool giver, LayoutMetrics metrics)
        {
            if (!giver)
            {
                return TubeBounds(position, capacity, metrics);
            }

            Rect arch = GiverBounds(position, metrics);
            return new Rect(arch.x, arch.y, arch.width, arch.height + metrics.HoverHeadroom);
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
