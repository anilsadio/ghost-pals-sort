using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The canvas mouse press as explicit states: not active until a press, then the press's DragKind (None, Pan,
    // Tube, ExtraSpot or Shelf) until the release. A moving drag (Tube, ExtraSpot, Shelf) starts once the mouse leaves the click threshold; a tube
    // press released before that is a click. All transitions are in this class; it holds no Unity objects.
    public sealed class DragStateMachine
    {
        public const float k_Threshold = 4f;

        public bool IsActive { get; private set; }
        public DragKind Kind { get; private set; }

        // The tube, shelf or slot pressed (-1 when the press did not start on one).
        public int TubeIndex { get; private set; } = -1;
        public int Slot { get; private set; } = -1;
        public int ShelfIndex { get; private set; } = -1;

        // True once the mouse left the threshold: the press is a drag, no longer a click.
        public bool Moved { get; private set; }

        public Vector2 StartMouse { get; private set; }
        public Vector2 StartBoardMouse { get; private set; }
        public Vector2 StartPosition { get; private set; }

        public void BeginPan(Vector2 mouse)
        {
            Begin(DragKind.Pan, mouse);
        }

        public void BeginNothing(Vector2 mouse)
        {
            Begin(DragKind.None, mouse);
        }

        public void BeginTube(Vector2 mouse, Vector2 boardMouse, int tubeIndex, int slot, Vector2 tubePosition)
        {
            Begin(DragKind.Tube, mouse);
            TubeIndex = tubeIndex;
            Slot = slot;
            StartBoardMouse = boardMouse;
            StartPosition = tubePosition;
        }

        public void BeginExtraSpot(Vector2 mouse, Vector2 boardMouse, Vector2 spotPosition)
        {
            Begin(DragKind.ExtraSpot, mouse);
            StartBoardMouse = boardMouse;
            StartPosition = spotPosition;
        }

        public void BeginShelf(Vector2 mouse, Vector2 boardMouse, int shelfIndex, Vector2 shelfPosition)
        {
            Begin(DragKind.Shelf, mouse);
            ShelfIndex = shelfIndex;
            StartBoardMouse = boardMouse;
            StartPosition = shelfPosition;
        }

        // The mouse moved with the button down. Returns true when this move starts a moving drag (once per press).
        public bool Drag(Vector2 mouse)
        {
            if (!IsActive || Moved || !CanMove || Vector2.Distance(mouse, StartMouse) < k_Threshold)
            {
                return false;
            }

            Moved = true;
            return true;
        }

        // Where the dragged thing goes for a mouse position in board space.
        public Vector2 TargetPosition(Vector2 boardMouse)
        {
            return StartPosition + (boardMouse - StartBoardMouse);
        }

        // The release. Returns true when it completes a click on a tube (press and release without a drag).
        public bool End()
        {
            bool click = IsActive && Kind == DragKind.Tube && !Moved && TubeIndex >= 0;
            IsActive = false;
            Kind = DragKind.None;
            return click;
        }

        private bool CanMove => Kind == DragKind.Tube || Kind == DragKind.ExtraSpot || Kind == DragKind.Shelf;

        private void Begin(DragKind kind, Vector2 mouse)
        {
            IsActive = true;
            Kind = kind;
            Moved = false;
            TubeIndex = -1;
            Slot = -1;
            ShelfIndex = -1;
            StartMouse = mouse;
            StartBoardMouse = Vector2.zero;
            StartPosition = Vector2.zero;
        }
    }
}
