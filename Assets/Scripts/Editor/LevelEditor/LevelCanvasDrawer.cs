using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The board: tubes at their level positions inside a phone frame. One click paints with the brush, a drag moves a
    // tube (or the extra spot), right-click removes a ghost, right/middle-drag pans and the wheel zooms.
    public sealed class LevelCanvasDrawer
    {
        private const float k_FrameHeightUnits = 12f;
        private const float k_FrameCenterY = 3f;
        private const float k_FrameAspect = 9f / 19.5f;
        private const float k_MinZoom = 15f;
        private const float k_MaxZoom = 200f;
        private const float k_DragThreshold = 4f;
        private const float k_ExtraMarkerRadius = 9f;
        private const float k_LabelHeight = 16f;
        private const float k_SlotHitRadius = 0.33f;
        private const string k_GiverArchPath = "Assets/Art/Tubes/PalGiver.png";
        private const string k_ShelfTexturePath = "Assets/Art/Board/Shelf.png";

        private static readonly Color s_Background = new Color(0.13f, 0.13f, 0.16f);
        private static readonly Color s_Grid = new Color(1f, 1f, 1f, 0.035f);
        private static readonly Color s_Axis = new Color(1f, 1f, 1f, 0.12f);
        private static readonly Color s_FrameFill = new Color(0.27f, 0.25f, 0.45f);
        private static readonly Color s_FrameEdge = new Color(1f, 1f, 1f, 0.35f);
        private static readonly Color s_TargetGlass = new Color(0.62f, 0.72f, 0.95f, 0.28f);
        private static readonly Color s_ReserveGlass = new Color(0.45f, 0.85f, 0.85f, 0.28f);
        private static readonly Color s_GiverGlass = new Color(0.72f, 0.52f, 0.92f, 0.32f);
        private static readonly Color s_TargetEdge = new Color(0.75f, 0.82f, 1f, 0.85f);
        private static readonly Color s_ReserveEdge = new Color(0.5f, 0.95f, 0.95f, 0.9f);
        private static readonly Color s_GiverEdge = new Color(0.85f, 0.65f, 1f, 0.9f);
        private static readonly Color s_Base = new Color(0.1f, 0.1f, 0.14f, 0.9f);
        private static readonly Color s_EmptySlot = new Color(1f, 1f, 1f, 0.08f);
        private static readonly Color s_Selection = new Color(1f, 0.84f, 0.2f);
        private static readonly Color s_Hover = new Color(1f, 1f, 1f, 0.75f);
        private static readonly Color s_EraseHover = new Color(1f, 0.35f, 0.3f);
        private static readonly Color s_Extra = new Color(0.3f, 0.95f, 0.6f);
        private static readonly Color s_Cloth = new Color(0.92f, 0.9f, 0.84f, 0.95f);
        private static readonly Color s_HudBand = new Color(0f, 0f, 0f, 0.22f);
        private static readonly Color s_ExtraFrame = new Color(0.3f, 0.95f, 0.6f, 0.6f);

        private static readonly Color s_ShelfFallback = new Color(0.5f, 0.5f, 0.5f, 1f);

        private static Texture2D s_ShelfTexture;
        private static Texture2D s_GiverArch;
        private static GUIStyle s_TubeLabel;
        private static GUIStyle s_ClothLabel;

        private readonly LevelEditorState m_State;
        private readonly Action m_Repaint;
        private readonly RuntimeFrame m_Frame = new();
        private readonly RuntimeFrame m_ExtraFrame = new();

        private bool m_Panning;
        private bool m_Dragging;
        private bool m_DragMoved;
        private bool m_DragIsExtra;
        private int m_DragTube = -1;
        private int m_DragSlot = -1;
        private int m_DragShelf = -1;
        private Rect m_LastView;
        private Vector2 m_DragStartMouse;
        private Vector2 m_DragStartBoardMouse;
        private Vector2 m_DragStartPosition;
        private int m_HoverTube = -1;
        private int m_HoverSlot = -1;
        private bool m_FitPending = true;

        public LevelCanvasDrawer(LevelEditorState state, Action repaint)
        {
            m_State = state;
            m_Repaint = repaint;
        }

        // Zooms and pans so the tubes and the extra spot fill the board (on the next draw, once its size is known).
        public void FitToContent()
        {
            m_FitPending = true;
        }

        // Where "+ Shelf" puts a new one: under the selected tube, else at the middle of the view.
        public Vector2 NewShelfPosition()
        {
            if (m_State.HasSelectedTube)
            {
                return LevelEdits.Position(m_State.GetTube(m_State.SelectedTube));
            }

            return ToBoard(m_LastView.center, m_LastView);
        }

        public void Draw(Rect rect)
        {
            EnsureStyles();
            // Only on Repaint: during Layout the rect is a placeholder, not the board's real size.
            if (m_FitPending && Event.current.type == EventType.Repaint && rect.width > 1f && rect.height > 1f)
            {
                m_FitPending = false;
                Fit(rect.size);
            }

            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            GUI.BeginClip(rect);
            var view = new Rect(0f, 0f, rect.width, rect.height);
            m_LastView = view;
            if (Event.current.type == EventType.Repaint)
            {
                DrawScene(view);
            }

            HandleEvents(view, controlId);
            GUI.EndClip();
        }

        private static void EnsureStyles()
        {
            if (s_TubeLabel != null)
            {
                return;
            }

            s_TubeLabel = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
            s_TubeLabel.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
            s_ClothLabel = new GUIStyle(EditorStyles.miniBoldLabel) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow };
            s_ClothLabel.normal.textColor = new Color(0.25f, 0.22f, 0.2f);
        }

        private void Fit(Vector2 size)
        {
            Vector2 spot = m_State.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath).vector2Value;
            float halfWidth = m_State.TubeWidth * 0.5f;
            Vector2 min = new Vector2(spot.x - halfWidth, spot.y);
            Vector2 max = new Vector2(spot.x + halfWidth, spot.y + m_State.TubeHeight(m_State.TargetCapacity));
            for (int tubeIndex = 0; tubeIndex < m_State.TubeCount; tubeIndex++)
            {
                SerializedProperty tube = m_State.GetTube(tubeIndex);
                Vector2 position = LevelEdits.Position(tube);
                min = Vector2.Min(min, new Vector2(position.x - halfWidth, position.y));
                if (IsArch(tube))
                {
                    Rect arch = BoardLayout.GiverBounds(position, m_State.LayoutMetrics);
                    min = Vector2.Min(min, arch.min);
                    max = Vector2.Max(max, arch.max);
                    continue;
                }

                max = Vector2.Max(max, new Vector2(position.x + halfWidth, position.y + m_State.TubeHeight(LevelEdits.Capacity(tube))));
            }

            for (int shelfIndex = 0; shelfIndex < m_State.ShelfCount; shelfIndex++)
            {
                Rect shelf = m_State.ShelfBounds(m_State.GetShelf(shelfIndex).vector2Value);
                min = Vector2.Min(min, shelf.min);
                max = Vector2.Max(max, shelf.max);
            }

            if (m_Frame.Compute(m_State, false))
            {
                min = Vector2.Min(min, m_Frame.Screen.min);
                max = Vector2.Max(max, m_Frame.Screen.max);
            }

            // Room for the labels above and below.
            min.y -= 0.6f;
            max.y += 0.6f;
            Vector2 extent = Vector2.Max(max - min, new Vector2(1f, 1f));
            m_State.Zoom = Mathf.Clamp(Mathf.Min(size.x * 0.85f / extent.x, size.y * 0.85f / extent.y), k_MinZoom, k_MaxZoom);
            Vector2 center = (min + max) * 0.5f;
            m_State.Pan = new Vector2(-center.x * m_State.Zoom, center.y * m_State.Zoom);
        }

        // --- Coordinates ---------------------------------------------------------------------------------------------

        private Vector2 ToCanvas(Vector2 board, Rect view)
        {
            return new Vector2(
                view.width * 0.5f + m_State.Pan.x + board.x * m_State.Zoom,
                view.height * 0.5f + m_State.Pan.y - board.y * m_State.Zoom);
        }

        private Vector2 ToBoard(Vector2 canvas, Rect view)
        {
            return new Vector2(
                (canvas.x - view.width * 0.5f - m_State.Pan.x) / m_State.Zoom,
                -(canvas.y - view.height * 0.5f - m_State.Pan.y) / m_State.Zoom);
        }

        private Rect TubeRect(Vector2 baseCenter, int capacity, Rect view)
        {
            float height = m_State.TubeHeight(capacity);
            Vector2 topLeft = ToCanvas(new Vector2(baseCenter.x - m_State.TubeWidth * 0.5f, baseCenter.y + height), view);
            return new Rect(topLeft.x, topLeft.y, m_State.TubeWidth * m_State.Zoom, height * m_State.Zoom);
        }

        private static Texture2D GiverArch()
        {
            if (s_GiverArch == null)
            {
                s_GiverArch = AssetDatabase.LoadAssetAtPath<Texture2D>(k_GiverArchPath);
            }

            return s_GiverArch;
        }

        private static bool IsArch(SerializedProperty tube)
        {
            return LevelEdits.Kind(tube) == TubeKind.Giver && GiverArch() != null;
        }

        private Rect GiverRect(Vector2 position, Rect view)
        {
            Rect bounds = BoardLayout.GiverBounds(position, m_State.LayoutMetrics);
            Vector2 topLeft = ToCanvas(new Vector2(bounds.xMin, bounds.yMax), view);
            return new Rect(topLeft.x, topLeft.y, bounds.width * m_State.Zoom, bounds.height * m_State.Zoom);
        }

        private Rect GiverSlotRect(Rect arch)
        {
            float size = Mathf.Min(arch.width * 0.7f, arch.height * 0.5f);
            return new Rect(arch.center.x - size * 0.5f, arch.yMax - arch.height * 0.12f - size, size, size);
        }

        private Rect HitRect(SerializedProperty tube, Rect view)
        {
            return IsArch(tube)
                ? GiverRect(LevelEdits.Position(tube), view)
                : TubeRect(LevelEdits.Position(tube), LevelEdits.Capacity(tube), view);
        }

        private Rect SlotRect(Vector2 baseCenter, int slot, Rect view)
        {
            Vector2 center = ToCanvas(new Vector2(baseCenter.x, baseCenter.y + m_State.BaseHeight + (slot + 0.5f) * m_State.SlotHeight), view);
            float size = Mathf.Min(m_State.TubeWidth * 0.86f, m_State.SlotHeight * 0.98f) * m_State.Zoom;
            return new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
        }

        // --- Drawing -------------------------------------------------------------------------------------------------

        private void DrawScene(Rect view)
        {
            EditorGUI.DrawRect(view, s_Background);
            DrawGrid(view);
            DrawFrame(view);
            DrawShelves(view);
            DrawExtraSpot(view);
            for (int tubeIndex = 0; tubeIndex < m_State.TubeCount; tubeIndex++)
            {
                DrawTube(tubeIndex, view);
            }

            GUI.Label(new Rect(8f, view.height - 18f, view.width - 16f, 16f),
                "Wheel: zoom · right/middle-drag: pan · drag a tube or shelf to move it", EditorStyles.miniLabel);
        }

        private void DrawGrid(Rect view)
        {
            Vector2 min = ToBoard(new Vector2(0f, view.height), view);
            Vector2 max = ToBoard(new Vector2(view.width, 0f), view);
            Handles.BeginGUI();
            for (int x = Mathf.FloorToInt(min.x); x <= Mathf.CeilToInt(max.x); x++)
            {
                Handles.color = x == 0 ? s_Axis : s_Grid;
                Handles.DrawLine(ToCanvas(new Vector2(x, min.y), view), ToCanvas(new Vector2(x, max.y), view));
            }

            for (int y = Mathf.FloorToInt(min.y); y <= Mathf.CeilToInt(max.y); y++)
            {
                Handles.color = y == 0 ? s_Axis : s_Grid;
                Handles.DrawLine(ToCanvas(new Vector2(min.x, y), view), ToCanvas(new Vector2(max.x, y), view));
            }

            Handles.EndGUI();
        }

        // The phone screen as the game will show this board: BoardLayout.FitBoard, the same fit the runtime uses, mapped
        // back into level space. The dotted outline is the refit after the Extra tube booster adds its tube.
        private void DrawFrame(Rect view)
        {
            if (!m_Frame.Compute(m_State, false))
            {
                DrawStaticFrame(view);
                return;
            }

            Rect screen = BoardToCanvas(m_Frame.Screen, view);
            float radius = Mathf.Min(screen.width, screen.height) * 0.08f;
            Fill(screen, s_FrameFill, radius);
            Fill(BoardToCanvas(m_Frame.HudTop, view), s_HudBand, 4f);
            Fill(BoardToCanvas(m_Frame.HudBottom, view), s_HudBand, 4f);
            GUI.Label(BoardToCanvas(m_Frame.HudTop, view), "HUD", EditorStyles.centeredGreyMiniLabel);
            GUI.Label(BoardToCanvas(m_Frame.HudBottom, view), "HUD", EditorStyles.centeredGreyMiniLabel);
            Frame(screen, s_FrameEdge, 2f, radius);
            GUI.Label(new Rect(screen.x - 40f, screen.y - 18f, screen.width + 80f, 18f),
                $"iPhone at runtime · board ×{m_Frame.Scale:0.00}", EditorStyles.centeredGreyMiniLabel);

            if (m_ExtraFrame.Compute(m_State, true) && m_ExtraFrame.Screen != m_Frame.Screen)
            {
                Rect extra = BoardToCanvas(m_ExtraFrame.Screen, view);
                Handles.BeginGUI();
                Handles.color = s_ExtraFrame;
                DrawDottedRect(extra);
                Handles.EndGUI();
                GUI.Label(new Rect(extra.x - 40f, extra.yMax + 2f, extra.width + 80f, 16f),
                    $"after ➕ Extra · ×{m_ExtraFrame.Scale:0.00}", EditorStyles.centeredGreyMiniLabel);
            }
        }

        private void DrawStaticFrame(Rect view)
        {
            float width = k_FrameHeightUnits * k_FrameAspect;
            Vector2 topLeft = ToCanvas(new Vector2(-width * 0.5f, k_FrameCenterY + k_FrameHeightUnits * 0.5f), view);
            var frame = new Rect(topLeft.x, topLeft.y, width * m_State.Zoom, k_FrameHeightUnits * m_State.Zoom);
            float radius = Mathf.Min(frame.width, frame.height) * 0.08f;
            Fill(frame, s_FrameFill, radius);
            Frame(frame, s_FrameEdge, 2f, radius);
            GUI.Label(new Rect(frame.x, frame.y - 18f, frame.width, 18f), "iPhone 9:19.5 (add tubes to see the runtime fit)", EditorStyles.centeredGreyMiniLabel);
        }

        private Rect BoardToCanvas(Rect board, Rect view)
        {
            Vector2 topLeft = ToCanvas(new Vector2(board.xMin, board.yMax), view);
            return new Rect(topLeft.x, topLeft.y, board.width * m_State.Zoom, board.height * m_State.Zoom);
        }

        private Rect ShelfRect(int shelfIndex, Rect view)
        {
            return BoardToCanvas(m_State.ShelfBounds(m_State.GetShelf(shelfIndex).vector2Value), view);
        }

        private void DrawShelves(Rect view)
        {
            if (s_ShelfTexture == null)
            {
                s_ShelfTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(k_ShelfTexturePath);
            }

            for (int shelfIndex = 0; shelfIndex < m_State.ShelfCount; shelfIndex++)
            {
                Rect rect = ShelfRect(shelfIndex, view);
                if (s_ShelfTexture != null)
                {
                    GUI.DrawTexture(rect, s_ShelfTexture, ScaleMode.StretchToFill, true);
                }
                else
                {
                    Fill(rect, s_ShelfFallback, 0f);
                }

                if (shelfIndex == m_State.SelectedShelf)
                {
                    Frame(Grow(rect, 4f), s_Selection, 3f, 4f);
                }
            }
        }

        private void DrawExtraSpot(Rect view)
        {
            Vector2 spot = m_State.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath).vector2Value;
            Rect area = TubeRect(spot, m_State.TargetCapacity, view);
            Handles.BeginGUI();
            Handles.color = m_State.ExtraSpotSelected ? s_Selection : s_Extra;
            DrawDottedRect(area);
            Vector2 marker = ToCanvas(spot, view);
            Vector3[] diamond =
            {
                marker + new Vector2(0f, -k_ExtraMarkerRadius),
                marker + new Vector2(k_ExtraMarkerRadius, 0f),
                marker + new Vector2(0f, k_ExtraMarkerRadius),
                marker + new Vector2(-k_ExtraMarkerRadius, 0f)
            };
            Handles.DrawSolidRectangleWithOutline(diamond, s_Extra, Color.white);
            Handles.EndGUI();
            GUI.Label(new Rect(area.x - 20f, area.yMin - k_LabelHeight, area.width + 40f, k_LabelHeight), "➕ EXTRA", s_TubeLabel);
        }

        private static void DrawDottedRect(Rect rect)
        {
            Handles.DrawDottedLine(new Vector3(rect.xMin, rect.yMin), new Vector3(rect.xMax, rect.yMin), 4f);
            Handles.DrawDottedLine(new Vector3(rect.xMax, rect.yMin), new Vector3(rect.xMax, rect.yMax), 4f);
            Handles.DrawDottedLine(new Vector3(rect.xMax, rect.yMax), new Vector3(rect.xMin, rect.yMax), 4f);
            Handles.DrawDottedLine(new Vector3(rect.xMin, rect.yMax), new Vector3(rect.xMin, rect.yMin), 4f);
        }

        private void DrawTube(int tubeIndex, Rect view)
        {
            SerializedProperty tube = m_State.GetTube(tubeIndex);
            TubeKind kind = LevelEdits.Kind(tube);
            int capacity = LevelEdits.Capacity(tube);
            Vector2 position = LevelEdits.Position(tube);
            Rect body = HitRect(tube, view);
            float radius = body.width * 0.32f;
            if (IsArch(tube))
            {
                DrawArch(tube, tubeIndex, body);
                return;
            }

            // A selected ghost is highlighted on its own; its tube is not selected then.
            bool selected = tubeIndex == m_State.SelectedTube && m_State.SelectedSlot < 0;

            Fill(body, Glass(kind), radius);
            DrawBase(tube, body, radius);
            Frame(body, Edge(kind), Mathf.Max(1.5f, m_State.Zoom * 0.03f), radius);
            DrawSlots(tube, tubeIndex, capacity, position, view);
            DrawCover(tube, body, radius);

            if (selected)
            {
                Frame(Grow(body, 4f), s_Selection, 3f, radius + 4f);
            }
            else if (tubeIndex == m_HoverTube)
            {
                Frame(Grow(body, 3f), new Color(1f, 1f, 1f, 0.35f), 2f, radius + 3f);
            }

            string title = TubeTitle(tube, kind);
            if (title != null)
            {
                GUI.Label(new Rect(body.x - 30f, body.yMin - k_LabelHeight - 2f, body.width + 60f, k_LabelHeight), title, s_TubeLabel);
            }

            GUI.Label(new Rect(body.x - 10f, body.yMax + 2f, body.width + 20f, k_LabelHeight), "#" + tubeIndex, s_TubeLabel);
        }

        private void DrawArch(SerializedProperty tube, int tubeIndex, Rect body)
        {
            bool selected = tubeIndex == m_State.SelectedTube && m_State.SelectedSlot < 0;
            GUI.DrawTexture(body, GiverArch(), ScaleMode.ScaleToFit, true, 0f, Color.white, 0f, 0f);
            Rect slot = GiverSlotRect(body);
            if (LevelEdits.ShownCount(tube) > 0)
            {
                DrawPal(slot, LevelEdits.Entries(tube).GetArrayElementAtIndex(0), 1f);
                if (tubeIndex == m_State.SelectedTube && m_State.SelectedSlot == 0)
                {
                    Frame(Grow(slot, 2f), s_Selection, 2.5f, slot.width * 0.3f);
                }
            }
            else
            {
                Fill(Shrink(slot, slot.width * 0.18f), s_EmptySlot, slot.width * 0.32f);
            }

            if (selected)
            {
                Frame(Grow(body, 4f), s_Selection, 3f, 8f);
            }
            else if (tubeIndex == m_HoverTube)
            {
                Frame(Grow(body, 3f), new Color(1f, 1f, 1f, 0.35f), 2f, 8f);
            }

            GUI.Label(new Rect(body.x - 30f, body.yMin - k_LabelHeight - 2f, body.width + 60f, k_LabelHeight), TubeTitle(tube, TubeKind.Giver), s_TubeLabel);
            GUI.Label(new Rect(body.x - 10f, body.yMax + 2f, body.width + 20f, k_LabelHeight), "#" + tubeIndex, s_TubeLabel);
        }

        private static string TubeTitle(SerializedProperty tube, TubeKind kind)
        {
            switch (kind)
            {
                case TubeKind.Reserve:
                    return "🅿️ Reserve";
                case TubeKind.Giver:
                    return "🎁 Giver ×" + tube.FindPropertyRelative(LevelEdits.k_GiverQueue).arraySize;
                default:
                    // A plain tube needs no title; a color tube says so (its color rings the glass).
                    return (PalColor)tube.FindPropertyRelative(LevelEdits.k_BoundColor).intValue != PalColor.None ? "Color tube" : null;
            }
        }

        private static Color Glass(TubeKind kind)
        {
            return kind switch
            {
                TubeKind.Reserve => s_ReserveGlass,
                TubeKind.Giver => s_GiverGlass,
                _ => s_TargetGlass
            };
        }

        private static Color Edge(TubeKind kind)
        {
            return kind switch
            {
                TubeKind.Reserve => s_ReserveEdge,
                TubeKind.Giver => s_GiverEdge,
                _ => s_TargetEdge
            };
        }

        private void DrawBase(SerializedProperty tube, Rect body, float radius)
        {
            float baseHeight = Mathf.Max(4f, m_State.BaseHeight * m_State.Zoom);
            var baseRect = new Rect(body.x, body.yMax - baseHeight, body.width, baseHeight);
            var bound = (PalColor)tube.FindPropertyRelative(LevelEdits.k_BoundColor).intValue;
            Fill(baseRect, bound != PalColor.None ? m_State.GetTint(bound) : s_Base, Mathf.Min(radius, baseHeight * 0.5f));
            if (bound != PalColor.None)
            {
                // A color tube: its color also rings the glass.
                Frame(body, m_State.GetTint(bound), 3f, radius);
            }
        }

        private void DrawSlots(SerializedProperty tube, int tubeIndex, int capacity, Vector2 position, Rect view)
        {
            SerializedProperty entries = LevelEdits.Entries(tube);
            int shown = LevelEdits.ShownCount(tube);
            bool hoverHere = tubeIndex == m_HoverTube && m_HoverSlot >= 0;
            for (int slot = 0; slot < capacity; slot++)
            {
                Rect rect = SlotRect(position, slot, view);
                if (slot >= shown)
                {
                    Fill(Shrink(rect, rect.width * 0.18f), s_EmptySlot, rect.width * 0.32f);
                    continue;
                }

                SerializedProperty entry = entries.GetArrayElementAtIndex(slot);
                DrawPal(rect, entry, 1f);
                if (tubeIndex == m_State.SelectedTube && slot == m_State.SelectedSlot)
                {
                    Frame(Grow(rect, 2f), s_Selection, 2.5f, rect.width * 0.3f);
                }
            }

            if (!hoverHere)
            {
                return;
            }

            // Hover feedback: what a click would do.
            if (m_HoverSlot < shown)
            {
                Color ring = m_State.Tool == BrushTool.Erase ? s_EraseHover : s_Hover;
                Frame(Grow(SlotRect(position, m_HoverSlot, view), 1f), ring, 2f, SlotRect(position, m_HoverSlot, view).width * 0.3f);
            }
            else if (m_State.Tool == BrushTool.Paint && LevelEdits.CanAdd(tube) && shown < capacity)
            {
                GhostGlyph.Draw(SlotRect(position, shown, view), m_State.GetTint(m_State.BrushColor), 0.45f);
            }
        }

        private void DrawPal(Rect rect, SerializedProperty entry, float alpha)
        {
            PalColor color = LevelEdits.EntryColor(entry);
            if (LevelEdits.EntryMystery(entry))
            {
                GhostGlyph.DrawMystery(rect, m_State.GetTint(color), alpha);
            }
            else
            {
                GhostGlyph.Draw(rect, m_State.GetTint(color), alpha);
            }
        }

        private void DrawCover(SerializedProperty tube, Rect body, float radius)
        {
            var cover = (PalColor)tube.FindPropertyRelative(LevelEdits.k_CoverColor).intValue;
            if (cover == PalColor.None)
            {
                return;
            }

            // Semi-transparent cloth so the Pals underneath stay editable.
            Color cloth = s_Cloth;
            cloth.a = 0.55f;
            Fill(body, cloth, radius);
            float size = Mathf.Min(body.width * 0.55f, 26f);
            var chip = new Rect(body.center.x - size * 0.5f, body.y + 6f, size, size);
            Fill(chip, m_State.GetTint(cover), size * 0.25f);
            Frame(chip, new Color(0f, 0f, 0f, 0.5f), 1.5f, size * 0.25f);
            GUI.Label(new Rect(body.x - 10f, chip.yMax + 1f, body.width + 20f, 14f), "covered", s_ClothLabel);
        }

        private static void Fill(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        private static void Frame(Rect rect, Color color, float width, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, width, radius);
        }

        private static Rect Grow(Rect rect, float amount)
        {
            return new Rect(rect.x - amount, rect.y - amount, rect.width + amount * 2f, rect.height + amount * 2f);
        }

        private static Rect Shrink(Rect rect, float amount)
        {
            return Grow(rect, -amount);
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
                    SetHover(-1, -1);
                    break;
                case EventType.ScrollWheel when view.Contains(current.mousePosition):
                    Zoom(current, view);
                    break;
                case EventType.KeyDown when m_State.HasSelectedShelf && !EditorGUIUtility.editingTextField
                    && (current.keyCode == KeyCode.Delete || current.keyCode == KeyCode.Backspace):
                    LevelEdits.RemoveShelf(m_State, m_State.SelectedShelf);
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
                SetHover(-1, -1);
                return;
            }

            int tubeIndex = FindTubeAt(mouse, view);
            SetHover(tubeIndex, tubeIndex >= 0 ? FindSlotAt(m_State.GetTube(tubeIndex), mouse, view) : -1);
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
            Vector2 before = ToBoard(current.mousePosition, view);
            m_State.Zoom = Mathf.Clamp(m_State.Zoom * (1f - current.delta.y * 0.05f), k_MinZoom, k_MaxZoom);
            Vector2 after = ToBoard(current.mousePosition, view);
            m_State.Pan += new Vector2(after.x - before.x, before.y - after.y) * m_State.Zoom;
            current.Use();
            m_Repaint();
        }

        private void OnMouseDown(Event current, Rect view, int controlId)
        {
            m_DragStartMouse = current.mousePosition;
            int tubeIndex = FindTubeAt(current.mousePosition, view);
            int slot = tubeIndex >= 0 ? FindSlotAt(m_State.GetTube(tubeIndex), current.mousePosition, view) : -1;

            if (current.button == 1 && tubeIndex >= 0 && slot >= 0 && slot < LevelEdits.ShownCount(m_State.GetTube(tubeIndex)))
            {
                // Right-click a ghost: remove it.
                LevelEdits.RemoveEntry(m_State, tubeIndex, slot);
                m_State.SelectTube(tubeIndex, -1);
                current.Use();
                m_Repaint();
                return;
            }

            GUIUtility.hotControl = controlId;
            current.Use();
            if (current.button != 0 || current.alt)
            {
                m_Panning = true;
                m_Dragging = false;
                return;
            }

            m_Panning = false;
            m_Dragging = true;
            m_DragMoved = false;
            m_DragIsExtra = false;
            m_DragShelf = -1;
            m_DragTube = tubeIndex;
            m_DragSlot = slot;
            m_DragStartBoardMouse = ToBoard(current.mousePosition, view);
            if (tubeIndex >= 0)
            {
                m_DragStartPosition = LevelEdits.Position(m_State.GetTube(tubeIndex));
                return;
            }

            if (HitExtra(current.mousePosition, view))
            {
                m_DragIsExtra = true;
                m_State.ClearSelection();
                m_State.ExtraSpotSelected = true;
                m_DragStartPosition = m_State.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath).vector2Value;
                return;
            }

            int shelfIndex = FindShelfAt(current.mousePosition, view);
            if (shelfIndex >= 0)
            {
                m_DragShelf = shelfIndex;
                m_State.SelectShelf(shelfIndex);
                m_DragStartPosition = LevelEdits.ShelfPosition(m_State.GetShelf(shelfIndex));
                m_Repaint();
                return;
            }

            m_State.ClearSelection();
            m_Dragging = false;
            m_Repaint();
        }

        private int FindShelfAt(Vector2 mouse, Rect view)
        {
            for (int shelfIndex = m_State.ShelfCount - 1; shelfIndex >= 0; shelfIndex--)
            {
                if (ShelfRect(shelfIndex, view).Contains(mouse))
                {
                    return shelfIndex;
                }
            }

            return -1;
        }

        private void OnMouseDrag(Event current, Rect view)
        {
            current.Use();
            if (m_Panning)
            {
                m_State.Pan += current.delta;
                m_Repaint();
                return;
            }

            if (!m_Dragging || (m_DragTube < 0 && !m_DragIsExtra && m_DragShelf < 0))
            {
                return;
            }

            if (!m_DragMoved && Vector2.Distance(current.mousePosition, m_DragStartMouse) < k_DragThreshold)
            {
                return;
            }

            if (!m_DragMoved && m_DragTube >= 0)
            {
                m_State.SelectTube(m_DragTube, -1);
            }

            m_DragMoved = true;
            Vector2 target = LevelEdits.SnapIfNeeded(m_State, m_DragStartPosition + (ToBoard(current.mousePosition, view) - m_DragStartBoardMouse));
            if (m_DragShelf >= 0)
            {
                LevelEdits.MoveShelf(m_State, m_DragShelf, target);
                m_Repaint();
                return;
            }

            SerializedProperty property = m_DragIsExtra
                ? m_State.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath)
                : m_State.GetTube(m_DragTube).FindPropertyRelative(LevelEdits.k_Position);
            LevelEdits.SetPosition(m_State, property, target);
            m_Repaint();
        }

        private void OnMouseUp(Event current)
        {
            GUIUtility.hotControl = 0;
            bool click = m_Dragging && !m_DragMoved && !m_DragIsExtra && m_DragTube >= 0;
            m_Dragging = false;
            m_Panning = false;
            current.Use();
            if (click)
            {
                ClickTube(m_DragTube, m_DragSlot);
            }

            m_Repaint();
        }

        private void ClickTube(int tubeIndex, int slot)
        {
            if (slot < 0)
            {
                // The rim or the base: just select the tube.
                m_State.SelectTube(tubeIndex, -1);
                return;
            }

            m_State.SelectTube(tubeIndex, -1);
            m_State.SelectedSlot = LevelEdits.ApplyBrushToSlot(m_State, tubeIndex, slot);
        }

        private int FindTubeAt(Vector2 mouse, Rect view)
        {
            for (int tubeIndex = m_State.TubeCount - 1; tubeIndex >= 0; tubeIndex--)
            {
                SerializedProperty tube = m_State.GetTube(tubeIndex);
                if (Grow(HitRect(tube, view), 3f).Contains(mouse))
                {
                    return tubeIndex;
                }
            }

            return -1;
        }

        // Only the ghost's body (or the empty slot's disc) counts as a slot; anywhere else inside the tube selects the tube.
        private int FindSlotAt(SerializedProperty tube, Vector2 mouse, Rect view)
        {
            Vector2 position = LevelEdits.Position(tube);
            int capacity = LevelEdits.Capacity(tube);
            bool arch = IsArch(tube);
            for (int slot = 0; slot < capacity; slot++)
            {
                Rect rect = arch ? GiverSlotRect(GiverRect(position, view)) : SlotRect(position, slot, view);
                if (Vector2.Distance(mouse, rect.center) <= rect.width * k_SlotHitRadius)
                {
                    return slot;
                }
            }

            return -1;
        }

        private bool HitExtra(Vector2 mouse, Rect view)
        {
            Vector2 spot = m_State.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath).vector2Value;
            return TubeRect(spot, m_State.TargetCapacity, view).Contains(mouse)
                || Vector2.Distance(ToCanvas(spot, view), mouse) <= k_ExtraMarkerRadius * 1.5f;
        }
    }
}
