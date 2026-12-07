using UnityEngine;

namespace GhostPalsSort.Presentation.Layout
{
    // A glass tube: gold base, one slot per capacity, rim on top.
    public sealed class StandardTubeShape : ITubeShape
    {
        private const float k_SlotCenter = 0.5f;

        public static readonly StandardTubeShape Instance = new();

        private StandardTubeShape()
        {
        }

        public TubeBody Body => TubeBody.Glass;

        public Vector3 SlotLocalPosition(int slot, LayoutMetrics metrics)
        {
            return new Vector3(0f, metrics.BaseHeight + (slot + k_SlotCenter) * metrics.SlotHeight, 0f);
        }

        public Vector3 SpawnLocalPosition(int slot, LayoutMetrics metrics)
        {
            return SlotLocalPosition(slot, metrics);
        }

        public float RimTopLocalY(int capacity, LayoutMetrics metrics)
        {
            return BoardLayout.TubeHeight(capacity, metrics.SlotHeight, metrics.BaseHeight, metrics.RimHeight);
        }

        public Rect BoundsRect(Vector2 position, int capacity, LayoutMetrics metrics)
        {
            return new Rect(position.x - metrics.TubeWidth * 0.5f, position.y, metrics.TubeWidth, RimTopLocalY(capacity, metrics));
        }
    }
}
