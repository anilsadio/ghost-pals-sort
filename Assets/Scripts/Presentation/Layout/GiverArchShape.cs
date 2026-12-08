using UnityEngine;

namespace GhostPalsSort.Presentation.Layout
{
    // A giver: the PalGiver arch with the next Pal standing on its bottom plate. A supplied Pal starts behind the
    // arch and steps out of the opening.
    public sealed class GiverArchShape : ITubeShape
    {
        public static readonly GiverArchShape Instance = new();

        private GiverArchShape()
        {
        }

        public TubeBody Body => TubeBody.Arch;

        public Vector3 SlotLocalPosition(int slot, LayoutMetrics metrics)
        {
            return new Vector3(0f, metrics.GiverSlotY + slot * metrics.SlotHeight, 0f);
        }

        public Vector3 SpawnLocalPosition(int slot, LayoutMetrics metrics)
        {
            Vector3 position = SlotLocalPosition(slot, metrics);
            position.z = metrics.GiverSpawnZ;
            return position;
        }

        public float RimTopLocalY(int capacity, LayoutMetrics metrics)
        {
            return BoardLayout.GiverBounds(Vector2.zero, metrics).height;
        }

        public Rect BoundsRect(Vector2 position, int capacity, LayoutMetrics metrics)
        {
            return BoardLayout.GiverBounds(position, metrics);
        }
    }
}
