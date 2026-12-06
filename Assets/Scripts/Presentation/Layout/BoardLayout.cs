using System;
using UnityEngine;

namespace GhostPalsSort.Presentation.Layout
{
    public static class BoardLayout
    {
        // Fallback cap when no BoardLayoutConfig is at hand; the game uses BoardLayoutConfig.MaxBoardScale.
        public const float k_DefaultMaxBoardScale = 1.35f;

        // Room above every tube for a lifted Pal, in slots.
        public const float k_HoverHeadroomSlots = 1.5f;

        // Hard cap on shelves per level: BoardView pool size and BoardFitter buffer.
        public const int k_MaxShelves = 16;

        // Shelf.png is 394x154 px; a shelf keeps that aspect whatever its width.
        public const float k_ShelfAspect = 125f / 265f;

        public static LayoutMetrics Metrics(float tubeWidth, float slotHeight, float baseHeight, float rimHeight)
        {
            return new LayoutMetrics(tubeWidth, slotHeight, baseHeight, rimHeight, slotHeight * k_HoverHeadroomSlots);
        }

        // The runtime board fit: side padding inside the safe area, HUD bands as fractions of its height, capped at
        // maxScale and floored at minScale (a floored board stays centered where the unfloored one would be).
        // boardBounds includes topHeadroom (room for a lifted Pal above the tallest tube): it counts for the scale,
        // but the tubes themselves are what gets centered, unless that would push the headroom into the top HUD band.
        // Shared by BoardFitter and the level editor so the editor shows exactly what the game does.
        public static FitResult FitBoard(Rect boardBounds, Rect safeWorldRect, float sidePadding, float hudTopFraction,
            float hudBottomFraction, float minScale, float maxScale, float topHeadroom = 0f)
        {
            Rect padded = Rect.MinMaxRect(safeWorldRect.xMin + sidePadding, safeWorldRect.yMin,
                safeWorldRect.xMax - sidePadding, safeWorldRect.yMax);
            float hudTop = padded.height * hudTopFraction;
            float hudBottom = padded.height * hudBottomFraction;
            FitResult fit = Fit(boardBounds, padded, hudTop, hudBottom, maxScale);
            float fitScale = fit.Scale;

            float headroom = Mathf.Clamp(topHeadroom, 0f, boardBounds.height);
            Vector2 tubesCenter = new Vector2(boardBounds.center.x, (boardBounds.yMin + boardBounds.yMax - headroom) * 0.5f);
            float availableTop = padded.yMax - Mathf.Max(0f, hudTop);
            float availableBottom = padded.yMin + Mathf.Max(0f, hudBottom);
            float offsetY = (availableTop + availableBottom) * 0.5f - tubesCenter.y * fitScale;
            float overTop = boardBounds.yMax * fitScale + offsetY - availableTop;
            if (overTop > 0f)
            {
                offsetY -= overTop;
            }

            Vector2 fitOffset = new Vector2(fit.Offset.x, offsetY);
            float scale = Mathf.Max(fitScale, minScale);
            Vector2 safeCenter = fitOffset + tubesCenter * fitScale;
            return new FitResult(scale, safeCenter - tubesCenter * scale);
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

        public static float ShelfWidth(LayoutMetrics metrics, float shelfWidthRatio)
        {
            return metrics.TubeWidth * shelfWidthRatio;
        }

        // widthScale stretches the shelf sideways (9-sliced); the height stays that of a standard shelf.
        public static Rect ShelfBounds(Vector2 position, LayoutMetrics metrics, float shelfWidthRatio, float widthScale = 1f)
        {
            float standardWidth = ShelfWidth(metrics, shelfWidthRatio);
            float width = standardWidth * (widthScale > 0f ? widthScale : 1f);
            float height = standardWidth * k_ShelfAspect;
            return new Rect(position.x - width * 0.5f, position.y - height, width, height);
        }

        public static Rect BoardBounds(ReadOnlySpan<Vector2> positions, ReadOnlySpan<int> capacities, LayoutMetrics metrics,
            ReadOnlySpan<Vector2> shelfPositions, float shelfWidthRatio)
        {
            return BoardBounds(positions, capacities, metrics, shelfPositions, shelfWidthRatio, ReadOnlySpan<float>.Empty);
        }

        public static Rect BoardBounds(ReadOnlySpan<Vector2> positions, ReadOnlySpan<int> capacities, LayoutMetrics metrics,
            ReadOnlySpan<Vector2> shelfPositions, float shelfWidthRatio, ReadOnlySpan<float> shelfWidthScales)
        {
            Rect bounds = BoardBounds(positions, capacities, metrics);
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
                Rect shelf = ShelfBounds(shelfPositions[shelfIndex], metrics, shelfWidthRatio,
                    shelfIndex < shelfWidthScales.Length ? shelfWidthScales[shelfIndex] : 1f);
                minX = Mathf.Min(minX, shelf.xMin);
                minY = Mathf.Min(minY, shelf.yMin);
                maxX = Mathf.Max(maxX, shelf.xMax);
                maxY = Mathf.Max(maxY, shelf.yMax);
            }

            return Rect.MinMaxRect(minX, minY, maxX, maxY);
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
