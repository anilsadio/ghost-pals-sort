using System.Collections.Generic;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    public static class TubeHitTester
    {
        public static int Hit(Vector2 boardLocalPoint, IReadOnlyList<TubeView> tubes, float margin)
        {
            int bestId = -1;
            float bestDistance = float.MaxValue;
            for (int tubeIndex = 0; tubeIndex < tubes.Count; tubeIndex++)
            {
                TubeView tube = tubes[tubeIndex];
                if (tube == null || !tube.gameObject.activeSelf)
                {
                    continue;
                }

                Rect rect = tube.GetBoardRect(margin);
                if (!rect.Contains(boardLocalPoint))
                {
                    continue;
                }

                float distance = (rect.center - boardLocalPoint).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestId = tube.TubeId;
                }
            }

            return bestId;
        }
    }
}
