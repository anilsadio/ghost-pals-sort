using System;
using UnityEngine;

namespace GhostPalsSort.Presentation.Layout
{
    // Where the Extra tube's shelf goes. A level shelf's top edge sits k_TopAboveTubeBase above the base of the tubes
    // standing on it; the extra tube gets a natural-width shelf at that height unless a level shelf already carries it.
    public static class ExtraTubeShelf
    {
        public const float k_TopAboveTubeBase = 0.25f;
        public const float k_SupportTolerance = 0.1f;

        public static bool TryPlan(ReadOnlySpan<Vector2> shelfPositions, ReadOnlySpan<float> shelfWidths,
            Vector2 tubeBase, LayoutMetrics metrics, float shelfWidthRatio, out Vector2 shelfPosition)
        {
            shelfPosition = new Vector2(tubeBase.x, tubeBase.y + k_TopAboveTubeBase);
            for (int shelfIndex = 0; shelfIndex < shelfPositions.Length; shelfIndex++)
            {
                float widthFactor = shelfIndex < shelfWidths.Length ? shelfWidths[shelfIndex] : 1f;
                Rect bounds = BoardLayout.ShelfBounds(shelfPositions[shelfIndex], metrics, shelfWidthRatio, widthFactor);
                bool sameHeight = Mathf.Abs(shelfPositions[shelfIndex].y - shelfPosition.y) <= k_SupportTolerance;
                bool underTube = tubeBase.x >= bounds.xMin - k_SupportTolerance && tubeBase.x <= bounds.xMax + k_SupportTolerance;
                if (sameHeight && underTube)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
