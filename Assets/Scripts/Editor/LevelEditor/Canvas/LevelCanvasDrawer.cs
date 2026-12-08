using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The board canvas: tubes at their level positions inside a phone frame. One click paints with the brush, a drag
    // moves a tube, shelf or the extra spot, right-click removes a ghost, right/middle-drag pans and the wheel zooms.
    // This class routes events; geometry, hit testing, drag states and painting live in their own classes.
    public sealed class LevelCanvasDrawer
    {
        private const float k_MinZoom = 15f;
        private const float k_MaxZoom = 200f;
        private const float k_FitFill = 0.85f;
        private const float k_FitLabelMargin = 0.6f;
        private const float k_WheelZoomStep = 0.05f;
        private const float k_MinViewSize = 1f;

        private readonly LevelEditorState m_State;
        private readonly LevelEditCommands m_Commands;
        private readonly BrushApplier m_Brush;
        private readonly Action m_Repaint;
        private readonly RuntimeFrame m_Frame = new();
        private readonly RuntimeFrame m_ExtraFrame = new();
        private readonly CanvasBoardGeometry m_Geometry;
        private readonly BoardHitTester m_HitTester;
        private readonly BoardPainter m_Painter;
        private readonly DragStateMachine m_Drag = new();

        private Rect m_LastView;
        private int m_DragUndoGroup;
        private int m_HoverTube = TubeIds.k_NoTube;
        private int m_HoverSlot = -1;
        private bool m_FitPending = true;

        public LevelCanvasDrawer(LevelEditorState state, LevelEditCommands commands, BrushApplier brush, Action repaint)
        {
            m_State = state;
            m_Commands = commands;
            m_Brush = brush;
            m_Repaint = repaint;
            m_Geometry = new CanvasBoardGeometry(state);
            m_HitTester = new BoardHitTester(m_Geometry);
            m_Painter = new BoardPainter(state, m_Geometry, m_Frame, m_ExtraFrame);
        }

        // Zooms and pans so the tubes and the extra spot fill the board (on the next draw, once its size is known).
        public void FitToContent()
        {
            m_FitPending = true;
        }

        // Where "+ Shelf" puts a new one: the top-right of the HUD top band, which no tube covers. Without tubes there
        // is no runtime frame, so it falls back to the middle of the view.
        public Vector2 NewShelfPosition()
        {
            if (m_Frame.Compute(m_State, false))
            {
                return TopRightShelfPosition(m_Frame.HudTop, m_State.ShelfBounds(Vector2.zero), LevelEditorState.k_SnapStep);
            }

            return CurrentTransform(m_LastView).ToBoard(m_LastView.center);
        }

        // The top-center position that puts a natural-width shelf against the band's top-right corner, snapped inward
        // (down and left) so the shelf stays inside the band. shelfBoundsAtOrigin is the shelf's rect at (0, 0).
        internal static Vector2 TopRightShelfPosition(Rect band, Rect shelfBoundsAtOrigin, float snapStep)
        {
            float x = band.xMax - shelfBoundsAtOrigin.xMax;
            float y = band.yMax;
            if (snapStep > 0f)
            {
                x = Mathf.Floor(x / snapStep) * snapStep;
                y = Mathf.Floor(y / snapStep) * snapStep;
            }

            return new Vector2(x, y);
        }

        public void Draw(Rect rect)
        {
            // Only on Repaint: during Layout the rect is a placeholder, not the board's real size.
            if (m_FitPending && Event.current.type == EventType.Repaint && rect.width > k_MinViewSize && rect.height > k_MinViewSize)
            {
                m_FitPending = false;
                Fit(rect.size);
            }

            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            GUI.BeginClip(rect);
            var view = new Rect(0f, 0f, rect.width, rect.height);
            m_LastView = view;
            m_Geometry.Update(CurrentTransform(view));
            if (Event.current.type == EventType.Repaint)
            {
                m_Painter.Paint(view, m_Geometry.Transform, m_HoverTube, m_HoverSlot);
            }

            HandleEvents(view, controlId);
            GUI.EndClip();
        }

        private CanvasTransform CurrentTransform(Rect view)
        {
            return new CanvasTransform(view.size, m_State.Pan, m_State.Zoom);
        }

        private void Fit(Vector2 size)
        {
            Rect content = m_ExtraFrame.Compute(m_State, true) ? m_ExtraFrame.Bounds : BoundsWithoutTubes();
            if (m_Frame.Compute(m_State, false))
            {
                content = Union(content, m_Frame.Screen);
            }

            // Room for the labels above and below.
            content = Rect.MinMaxRect(content.xMin, content.yMin - k_FitLabelMargin, content.xMax, content.yMax + k_FitLabelMargin);
            CanvasTransform fitted = CanvasTransform.Fit(content, size, k_FitFill, k_MinZoom, k_MaxZoom);
            m_State.Zoom = fitted.Zoom;
            m_State.Pan = fitted.Pan;
        }

        // A level without tubes still shows its extra spot and shelves.
        private Rect BoundsWithoutTubes()
        {
            Rect bounds = StandardTubeShape.Instance.BoundsRect(m_State.ExtraSpotProperty.vector2Value, m_State.ExtraTubeCapacity, m_State.LayoutMetrics);
            for (int shelfIndex = 0; shelfIndex < m_State.ShelfCount; shelfIndex++)
            {
                bounds = Union(bounds, m_State.ShelfBounds(m_State.GetShelf(shelfIndex).vector2Value, m_State.GetShelfWidth(shelfIndex)));
            }

            return bounds;
        }

        private static Rect Union(Rect first, Rect second)
        {
            return Rect.MinMaxRect(Mathf.Min(first.xMin, second.xMin), Mathf.Min(first.yMin, second.yMin),
                Mathf.Max(first.xMax, second.xMax), Mathf.Max(first.yMax, second.yMax));
        }

        // --- Input ---------------------------------------------------------------------------------------------------

        private void HandleEvents(Rect view, int controlId)
        {
            Event current = Event.current;
            switch (current.type)
            {
                case EventType.MouseMove:
                    UpdateHover(current.mousePosition, view);
                    break;
                case EventType.MouseLeaveWindow:
                    SetHover(TubeIds.k_NoTube, -1);
                    break;
                case EventType.ScrollWheel when view.Contains(current.mousePosition):
                    Zoom(current, view);
                    break;
                case EventType.KeyDown when m_State.HasSelectedShelf && !EditorGUIUtility.editingTextField
                    && (current.keyCode == KeyCode.Delete || current.keyCode == KeyCode.Backspace):
                    m_Commands.RemoveShelf(m_State.SelectedShelf);
                    current.Use();
                    m_Repaint();
                    break;
                case EventType.MouseDown when view.Contains(current.mousePosition):
                    OnMouseDown(current, view, controlId);
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == controlId:
                    OnMouseDrag(current, view);
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == controlId:
                    OnMouseUp(current);
                    break;
            }
        }

        private void UpdateHover(Vector2 mouse, Rect view)
        {
            if (!view.Contains(mouse))
            {
                SetHover(TubeIds.k_NoTube, -1);
                return;
            }

            int tubeIndex = m_HitTester.FindTube(mouse);
            SetHover(tubeIndex, tubeIndex != TubeIds.k_NoTube ? m_HitTester.FindSlot(tubeIndex, mouse) : -1);
        }

        private void SetHover(int tubeIndex, int slot)
        {
            if (tubeIndex == m_HoverTube && slot == m_HoverSlot)
            {
                return;
            }

            m_HoverTube = tubeIndex;
            m_HoverSlot = slot;
            m_Repaint();
        }

        private void Zoom(Event current, Rect view)
        {
            CanvasTransform zoomed = CurrentTransform(view).ZoomAt(current.mousePosition, 1f - current.delta.y * k_WheelZoomStep, k_MinZoom, k_MaxZoom);
            m_State.Zoom = zoomed.Zoom;
            m_State.Pan = zoomed.Pan;
            current.Use();
            m_Repaint();
        }

        private void OnMouseDown(Event current, Rect view, int controlId)
        {
            Vector2 mouse = current.mousePosition;
            BoardHit hit = m_HitTester.Test(mouse);
            if (current.button == 1 && IsOnGhost(hit))
            {
                // Right-click a ghost: remove it.
                m_Commands.RemoveEntry(hit.TubeIndex, hit.Slot);
                m_State.SelectTube(hit.TubeIndex, -1);
                current.Use();
                m_Repaint();
                return;
            }

            GUIUtility.hotControl = controlId;
            current.Use();
            if (current.button != 0 || current.alt)
            {
                m_Drag.BeginPan(mouse);
                return;
            }

            Vector2 boardMouse = CurrentTransform(view).ToBoard(mouse);
            switch (hit.Kind)
            {
                case BoardHitKind.Tube:
                    m_Drag.BeginTube(mouse, boardMouse, hit.TubeIndex, hit.Slot, m_State.GetTube(hit.TubeIndex).Position);
                    break;
                case BoardHitKind.ExtraSpot:
                    m_State.SelectExtraSpot();
                    m_Drag.BeginExtraSpot(mouse, boardMouse, m_State.ExtraSpotProperty.vector2Value);
                    break;
                case BoardHitKind.Shelf:
                    m_State.SelectShelf(hit.ShelfIndex);
                    m_Drag.BeginShelf(mouse, boardMouse, hit.ShelfIndex, m_State.GetShelf(hit.ShelfIndex).vector2Value);
                    m_Repaint();
                    break;
                default:
                    m_State.ClearSelection();
                    m_Drag.BeginNothing(mouse);
                    m_Repaint();
                    break;
            }
        }

        private bool IsOnGhost(BoardHit hit)
        {
            return hit.Kind == BoardHitKind.Tube && hit.Slot >= 0 && hit.Slot < m_State.GetTube(hit.TubeIndex).ShownCount;
        }

        private void OnMouseDrag(Event current, Rect view)
        {
            current.Use();
            if (m_Drag.Kind == DragKind.Pan)
            {
                m_State.Pan += current.delta;
                m_Repaint();
                return;
            }

            if (m_Drag.Drag(current.mousePosition))
            {
                m_DragUndoGroup = m_Commands.BeginDragGroup();
                if (m_Drag.Kind == DragKind.Tube)
                {
                    m_State.SelectTube(m_Drag.TubeIndex, -1);
                }
            }

            if (!m_Drag.Moved)
            {
                return;
            }

            Vector2 target = m_State.Snap(m_Drag.TargetPosition(CurrentTransform(view).ToBoard(current.mousePosition)));
            switch (m_Drag.Kind)
            {
                case DragKind.Tube:
                    m_Commands.MoveTube(m_Drag.TubeIndex, target);
                    break;
                case DragKind.ExtraSpot:
                    m_Commands.MoveExtraSpot(target);
                    break;
                case DragKind.Shelf:
                    m_Commands.MoveShelf(m_Drag.ShelfIndex, target);
                    break;
            }

            m_Repaint();
        }

        private void OnMouseUp(Event current)
        {
            GUIUtility.hotControl = 0;
            current.Use();
            DragKind kind = m_Drag.Kind;
            bool moved = m_Drag.Moved;
            bool click = m_Drag.End();
            if (moved)
            {
                m_Commands.EndDragGroup(m_DragUndoGroup, MoveUndoName(kind));
            }

            if (click)
            {
                ClickTube(m_Drag.TubeIndex, m_Drag.Slot);
            }

            m_Repaint();
        }

        private static string MoveUndoName(DragKind kind)
        {
            return kind switch
            {
                DragKind.Shelf => LevelEditCommands.k_MoveShelfName,
                DragKind.ExtraSpot => LevelEditCommands.k_MoveExtraSpotName,
                _ => LevelEditCommands.k_MoveTubeName
            };
        }

        private void ClickTube(int tubeIndex, int slot)
        {
            m_State.SelectTube(tubeIndex, -1);
            if (slot >= 0)
            {
                m_State.SelectSlot(m_Brush.ApplyToSlot(tubeIndex, slot));
            }
        }
    }
}
