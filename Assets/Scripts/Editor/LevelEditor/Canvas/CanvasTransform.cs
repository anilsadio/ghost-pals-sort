using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Maps between board space (level units, y up) and canvas space (GUI points inside the board view, y down).
    // The board origin sits at the view's center plus Pan; Zoom is points per level unit.
    public readonly struct CanvasTransform
    {
        public readonly Vector2 ViewSize;
        public readonly Vector2 Pan;
        public readonly float Zoom;

        public CanvasTransform(Vector2 viewSize, Vector2 pan, float zoom)
        {
            ViewSize = viewSize;
            Pan = pan;
            Zoom = zoom;
        }

        // The view that shows `content` (board space) centered, filling `fill` of the smaller relative extent.
        public static CanvasTransform Fit(Rect content, Vector2 viewSize, float fill, float minZoom, float maxZoom)
        {
            Vector2 extent = Vector2.Max(content.size, Vector2.one);
            float zoom = Mathf.Clamp(Mathf.Min(viewSize.x * fill / extent.x, viewSize.y * fill / extent.y), minZoom, maxZoom);
            Vector2 center = content.center;
            return new CanvasTransform(viewSize, new Vector2(-center.x * zoom, center.y * zoom), zoom);
        }

        public Vector2 ToCanvas(Vector2 board)
        {
            return new Vector2(
                ViewSize.x * 0.5f + Pan.x + board.x * Zoom,
                ViewSize.y * 0.5f + Pan.y - board.y * Zoom);
        }

        public Vector2 ToBoard(Vector2 canvas)
        {
            return new Vector2(
                (canvas.x - ViewSize.x * 0.5f - Pan.x) / Zoom,
                -(canvas.y - ViewSize.y * 0.5f - Pan.y) / Zoom);
        }

        public Rect ToCanvas(Rect board)
        {
            Vector2 topLeft = ToCanvas(new Vector2(board.xMin, board.yMax));
            return new Rect(topLeft.x, topLeft.y, board.width * Zoom, board.height * Zoom);
        }

        public CanvasTransform WithPan(Vector2 pan)
        {
            return new CanvasTransform(ViewSize, pan, Zoom);
        }

        // Scales the zoom (clamped) and shifts the pan so the board point under `canvasPoint` stays under it.
        public CanvasTransform ZoomAt(Vector2 canvasPoint, float factor, float minZoom, float maxZoom)
        {
            Vector2 before = ToBoard(canvasPoint);
            float zoom = Mathf.Clamp(Zoom * factor, minZoom, maxZoom);
            var zoomed = new CanvasTransform(ViewSize, Pan, zoom);
            Vector2 after = zoomed.ToBoard(canvasPoint);
            return zoomed.WithPan(Pan + new Vector2(after.x - before.x, before.y - after.y) * zoom);
        }
    }
}
