using UnityEngine;

namespace GhostPalsSort.Presentation.Layout
{
    public readonly struct FitResult
    {
        public readonly float Scale;
        public readonly Vector2 Offset;

        public FitResult(float scale, Vector2 offset)
        {
            Scale = scale;
            Offset = offset;
        }
    }
}
