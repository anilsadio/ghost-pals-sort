using UnityEngine;

namespace GhostPalsSort.Presentation.Layout
{
    // Strategy for the geometry and parts of one tube kind, in the tube's local space (origin = bottom center).
    // Implementations are stateless singletons picked by TubeShapes.For.
    public interface ITubeShape
    {
        // Glass (body sprite, cap, label) or the giver arch.
        TubeBody Body { get; }

        Vector3 SlotLocalPosition(int slot, LayoutMetrics metrics);

        // Where a Pal supplied into this slot appears before it moves to the slot.
        Vector3 SpawnLocalPosition(int slot, LayoutMetrics metrics);

        float RimTopLocalY(int capacity, LayoutMetrics metrics);

        // The drawn rect in board space (no hover headroom, no touch margin).
        Rect BoundsRect(Vector2 position, int capacity, LayoutMetrics metrics);
    }
}
