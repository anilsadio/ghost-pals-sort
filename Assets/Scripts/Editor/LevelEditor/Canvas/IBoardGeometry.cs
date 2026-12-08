using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Where the board's parts are on the canvas right now (canvas space), for drawing and hit testing.
    public interface IBoardGeometry
    {
        int TubeCount { get; }

        int ShelfCount { get; }

        // The area a click selects the tube from (its glass or arch).
        Rect TubeRect(int tubeIndex);

        int SlotCount(int tubeIndex);

        // The disc a Pal occupies, or an empty slot would.
        Rect SlotRect(int tubeIndex, int slot);

        // The dotted area where the Extra tube appears, and its diamond marker.
        Rect ExtraArea { get; }

        Vector2 ExtraMarker { get; }

        Rect ShelfRect(int shelfIndex);
    }
}
