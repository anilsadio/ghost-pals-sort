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

        // Hard cap on tubes per level (extra tube included): BoardSpawner pools and mirror, BoardFitter buffers.
        public const int k_MaxTubes = 20;

        // Hard cap on shelves per level: BoardSpawner pool size and BoardFitter buffer.
        public const int k_MaxShelves = 16;

        // Shelf.png is 366x154 px; a shelf keeps that aspect whatever its width.
        public const float k_ShelfAspect = 154f / 366f;

        // PalGiver.png is 1052x1530 px; one slot of arch keeps that aspect whatever its width, more slots stretch the pillars.
        public const float k_GiverAspect = 1530f / 1052f;

        public static LayoutMetrics Metrics(float tubeWidth, float slotHeight, float baseHeight, float rimHeight,
            float giverWidthRatio = LayoutMetrics.k_DefaultGiverWidthRatio, float giverSlotY = LayoutMetrics.k_DefaultGiverSlotY,
            float giverSpawnZ = LayoutMetrics.k_DefaultGiverSpawnZ)
        {
            return new LayoutMetrics(tubeWidth, slotHeight, baseHeight, rimHeight, slotHeight * k_HoverHeadroomSlots,
                giverWidthRatio, giverSlotY, giverSpawnZ);
        }

        // The runtime board fit: side padding inside the safe area, HUD bands as fractions of its width (the HUD canvas
        // matches width, so its bands are a fixed share of the width on every aspect ratio), capped at
        // k_MaxBoardScale and floored at minScale (a floored board stays centered where the unfloored one would be).
        // Shared by BoardFitter and the level editor so the editor shows exactly what the game does.
        public static FitResult FitBoard(Rect boardBounds, Rect safeWorldRect, float sidePadding, float hudTopToWidth,
            float hudBottomToWidth, float minScale)
        {
            Rect padded = Rect.MinMaxRect(safeWorldRect.xMin + sidePadding, safeWorldRect.yMin,
                safeWorldRect.xMax - sidePadding, safeWorldRect.yMax);
            float hudTop = safeWorldRect.width * hudTopToWidth;
            float hudBottom = safeWorldRect.width * hudBottomToWidth;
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

        public static float GiverWidth(LayoutMetrics metrics)
        {
            return metrics.TubeWidth * metrics.GiverWidthRatio;
        }

        // One-slot arch height, plus one slot height per extra visible slot (slots below 1 count as 1).
        public static float GiverHeight(int slots, LayoutMetrics metrics)
        {
            return GiverWidth(metrics) * k_GiverAspect + (Mathf.Max(slots, 1) - 1) * metrics.SlotHeight;
        }

        // The arch rect: bottom-center at the position, width = TubeWidth * GiverWidthRatio, height from GiverHeight.
        public static Rect GiverBounds(Vector2 position, int slots, LayoutMetrics metrics)
        {
            float width = GiverWidth(metrics);
            return new Rect(position.x - width * 0.5f, position.y, width, GiverHeight(slots, metrics));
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

        // Union of every tube's shape rect (plus hover headroom above it) and every shelf rect. Tubes are counted up
        // to the shortest of the three tube spans; no tubes gives Rect.zero (shelves alone are not a board).
        public static Rect BoardBounds(ReadOnlySpan<Vector2> positions, ReadOnlySpan<int> capacities,
            ReadOnlySpan<ITubeShape> shapes, LayoutMetrics metrics, ReadOnlySpan<Vector2> shelfPositions, float shelfWidthRatio)
        {
            int count = Mathf.Min(positions.Length, Mathf.Min(capacities.Length, shapes.Length));
            if (count == 0)
            {
                return Rect.zero;
            }

            Rect first = TubeFootprint(positions[0], capacities[0], shapes[0], metrics);
            var min = new Vector2(first.xMin, first.yMin);
            var max = new Vector2(first.xMax, first.yMax);
            for (int tubeIndex = 1; tubeIndex < count; tubeIndex++)
            {
                Encapsulate(TubeFootprint(positions[tubeIndex], capacities[tubeIndex], shapes[tubeIndex], metrics), ref min, ref max);
            }

            for (int shelfIndex = 0; shelfIndex < shelfPositions.Length; shelfIndex++)
            {
                Encapsulate(ShelfBounds(shelfPositions[shelfIndex], metrics, shelfWidthRatio), ref min, ref max);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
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

        private static Rect TubeFootprint(Vector2 position, int capacity, ITubeShape shape, LayoutMetrics metrics)
        {
            Rect rect = shape.BoundsRect(position, capacity, metrics);
            rect.height += metrics.HoverHeadroom;
            return rect;
        }

        private static void Encapsulate(Rect rect, ref Vector2 min, ref Vector2 max)
        {
            min = Vector2.Min(min, new Vector2(rect.xMin, rect.yMin));
            max = Vector2.Max(max, new Vector2(rect.xMax, rect.yMax));
        }
    }
}
