namespace GhostPalsSort.Editor.LevelEditor
{
    // What the mouse press that is in progress on the canvas will do.
    public enum DragKind
    {
        // Nothing to drag (a press on empty board).
        None = 0,

        // Right/middle button or alt: the view follows the mouse.
        Pan = 1,

        // Left press on a tube: a click paints or selects, a drag past the threshold moves the tube.
        Tube = 2,

        // Left press on the Extra spot: a drag moves it.
        ExtraSpot = 3,

        // Left press on a shelf: a drag moves it.
        Shelf = 4
    }
}
