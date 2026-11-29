using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    public sealed class LevelCanvasDrawer
    {
        private const float k_FrameHeightUnits = 12f;
        private const float k_FrameCenterY = 3f;
        private const float k_FrameAspect = 9f / 19.5f;
        private const float k_MinZoom = 15f;
        private const float k_MaxZoom = 200f;
        private const float k_DragThreshold = 4f;
        private const float k_ExtraMarkerRadius = 9f;

        private static readonly Color s_BackgroundColor = new Color(0.16f, 0.16f, 0.18f);
        private static readonly Color s_GridColor = new Color(1f, 1f, 1f, 0.06f);
        private static readonly Color s_AxisColor = new Color(1f, 1f, 1f, 0.2f);
        private static readonly Color s_FrameFill = new Color(0.22f, 0.22f, 0.26f);
        private static readonly Color s_TargetBody = new Color(0.55f, 0.58f, 0.64f);
        private static readonly Color s_ReserveBody = new Color(0.35f, 0.62f, 0.85f);
        private static readonly Color s_GiverBody = new Color(0.65f, 0.45f, 0.8f);
        private static readonly Color s_Selection = new Color(1f, 0.85f, 0.2f);
        private static readonly Color s_Extra = new Color(0.3f, 0.95f, 0.6f);

        private static GUIStyle s_CenteredLabel;

        private readonly LevelEditorState m_State;

        private bool m_Panning;
        private bool m_Dragging;
        private bool m_DragMoved;
        private bool m_DragWasSelected;
        private bool m_DragIsExtra;
        private int m_DragTube;
        private int m_DragSlot;
        private Vector2 m_DragStartMouse;
        private Vector2 m_DragStartBoardMouse;
        private Vector2 m_DragStartPosition;

        public LevelCanvasDrawer(LevelEditorState state)
        {
            m_State = state;
        }

        public void Draw(Rect rect)
        {
            EnsureStyles();
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            GUI.BeginGroup(rect);
            var local = new Rect(0f, 0f, rect.width, rect.height);
            if (Event.current.type == EventType.Repaint)
            {
                DrawScene(local);
            }

            HandleEvents(local, controlId);
            GUI.EndGroup();
        }

        private static void EnsureStyles()
        {
            if (s_CenteredLabel != null)
            {
                return;
            }

            s_CenteredLabel = new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter };
            s_CenteredLabel.normal.textColor = Color.white;
        }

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

        private Rect BoardRectToCanvas(Vector2 baseCenter, int capacity, Rect view)
        {
            float height = m_State.TubeHeight(capacity);
            Vector2 topLeft = ToCanvas(new Vector2(baseCenter.x - m_State.TubeWidth * 0.5f, baseCenter.y + height), view);
            return new Rect(topLeft.x, topLeft.y, m_State.TubeWidth * m_State.Zoom, height * m_State.Zoom);
        }

        private Vector2 SlotCenter(Vector2 baseCenter, int slot, Rect view)
        {
            return ToCanvas(new Vector2(baseCenter.x, baseCenter.y + m_State.BaseHeight + (slot + 0.5f) * m_State.SlotHeight), view);
        }

        private float SlotRadius()
        {
            return Mathf.Min(m_State.TubeWidth, m_State.SlotHeight) * 0.42f * m_State.Zoom;
        }

        private void DrawScene(Rect view)
        {
            EditorGUI.DrawRect(view, s_BackgroundColor);
            DrawGrid(view);
            DrawFrame(view);
            DrawExtraSpot(view);
            int count = m_State.TubeCount;
            for (int tubeIndex = 0; tubeIndex < count; tubeIndex++)
            {
                DrawTube(tubeIndex, view);
            }
        }

        private void DrawGrid(Rect view)
        {
            Vector2 min = ToBoard(new Vector2(0f, view.height), view);
            Vector2 max = ToBoard(new Vector2(view.width, 0f), view);
            Handles.BeginGUI();
            for (int x = Mathf.FloorToInt(min.x); x <= Mathf.CeilToInt(max.x); x++)
            {
                Handles.color = x == 0 ? s_AxisColor : s_GridColor;
                Vector2 from = ToCanvas(new Vector2(x, min.y), view);
                Vector2 to = ToCanvas(new Vector2(x, max.y), view);
                Handles.DrawLine(from, to);
            }

            for (int y = Mathf.FloorToInt(min.y); y <= Mathf.CeilToInt(max.y); y++)
            {
                Handles.color = y == 0 ? s_AxisColor : s_GridColor;
                Vector2 from = ToCanvas(new Vector2(min.x, y), view);
                Vector2 to = ToCanvas(new Vector2(max.x, y), view);
                Handles.DrawLine(from, to);
            }

            Handles.EndGUI();
        }

        private void DrawFrame(Rect view)
        {
            float width = k_FrameHeightUnits * k_FrameAspect;
            Vector2 topLeft = ToCanvas(new Vector2(-width * 0.5f, k_FrameCenterY + k_FrameHeightUnits * 0.5f), view);
            var frame = new Rect(topLeft.x, topLeft.y, width * m_State.Zoom, k_FrameHeightUnits * m_State.Zoom);
            Handles.BeginGUI();
            Handles.DrawSolidRectangleWithOutline(frame, s_FrameFill, new Color(1f, 1f, 1f, 0.5f));
            Handles.EndGUI();
            GUI.Label(new Rect(frame.x, frame.y - 18f, frame.width, 18f), "iPhone 9:19.5 safe area", EditorStyles.centeredGreyMiniLabel);
        }

        private void DrawExtraSpot(Rect view)
        {
            Vector2 spot = m_State.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath).vector2Value;
            Rect ghost = BoardRectToCanvas(spot, m_State.TargetCapacity, view);
            Handles.BeginGUI();
            Handles.color = m_State.ExtraSpotSelected ? s_Selection : s_Extra;
            DrawDottedRect(ghost);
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
            GUI.Label(new Rect(ghost.x - 10f, ghost.yMin - 16f, ghost.width + 20f, 16f), "EXTRA", EditorStyles.centeredGreyMiniLabel);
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
            var kind = (TubeKind)tube.FindPropertyRelative("m_Kind").intValue;
            int capacity = Mathf.Max(1, tube.FindPropertyRelative("m_Capacity").intValue);
            Vector2 position = tube.FindPropertyRelative("m_Position").vector2Value;
            Rect body = BoardRectToCanvas(position, capacity, view);

            EditorGUI.DrawRect(body, KindColor(kind));
            DrawBands(tube, body);
            DrawSlots(tube, kind, capacity, position, view);
            DrawCover(tube, body);
            if (kind == TubeKind.Giver)
            {
                DrawGiverDoor(tube, body);
            }

            if (tubeIndex == m_State.SelectedTube)
            {
                Handles.BeginGUI();
                Handles.DrawSolidRectangleWithOutline(body, Color.clear, s_Selection);
                Handles.EndGUI();
            }

            GUI.Label(new Rect(body.x, body.yMax + 1f, body.width, 16f), tubeIndex.ToString(), EditorStyles.centeredGreyMiniLabel);
        }

        private static Color KindColor(TubeKind kind)
        {
            return kind switch
            {
                TubeKind.Reserve => s_ReserveBody,
                TubeKind.Giver => s_GiverBody,
                _ => s_TargetBody
            };
        }

        private void DrawBands(SerializedProperty tube, Rect body)
        {
            float baseHeight = m_State.BaseHeight * m_State.Zoom;
            float rimHeight = m_State.RimHeight * m_State.Zoom;
            EditorGUI.DrawRect(new Rect(body.x, body.yMax - baseHeight, body.width, baseHeight), new Color(0f, 0f, 0f, 0.35f));
            EditorGUI.DrawRect(new Rect(body.x, body.y, body.width, rimHeight), new Color(1f, 1f, 1f, 0.25f));
            var bound = (PalColor)tube.FindPropertyRelative("m_BoundColor").intValue;
            if (bound != PalColor.None)
            {
                EditorGUI.DrawRect(new Rect(body.x, body.yMax - baseHeight, body.width, baseHeight), m_State.GetTint(bound));
            }
        }

        private void DrawSlots(SerializedProperty tube, TubeKind kind, int capacity, Vector2 position, Rect view)
        {
            float radius = SlotRadius();
            for (int slot = 0; slot < capacity; slot++)
            {
                DrawDisc(SlotCenter(position, slot, view), radius, new Color(0f, 0f, 0f, 0.3f), false, PalColor.None);
            }

            if (kind == TubeKind.Giver)
            {
                SerializedProperty queue = tube.FindPropertyRelative("m_GiverQueue");
                int visible = Mathf.Min(tube.FindPropertyRelative("m_GiverVisibleSlots").intValue, Mathf.Min(capacity, queue.arraySize));
                for (int slot = 0; slot < visible; slot++)
                {
                    DrawEntry(queue.GetArrayElementAtIndex(slot), SlotCenter(position, slot, view), radius);
                }

                return;
            }

            SerializedProperty contents = tube.FindPropertyRelative("m_Contents");
            int filled = Mathf.Min(capacity, contents.arraySize);
            for (int slot = 0; slot < filled; slot++)
            {
                DrawEntry(contents.GetArrayElementAtIndex(slot), SlotCenter(position, slot, view), radius);
            }
        }

        private void DrawEntry(SerializedProperty entry, Vector2 center, float radius)
        {
            var color = (PalColor)entry.FindPropertyRelative("m_Color").intValue;
            bool mystery = entry.FindPropertyRelative("m_IsMystery").boolValue;
            DrawDisc(center, radius, mystery ? new Color(0.5f, 0.5f, 0.5f) : m_State.GetTint(color), mystery, color);
        }

        private void DrawDisc(Vector2 center, float radius, Color fill, bool mystery, PalColor trueColor)
        {
            Handles.BeginGUI();
            Handles.color = fill;
            Handles.DrawSolidDisc(center, Vector3.forward, radius);
            if (mystery)
            {
                Handles.color = m_State.GetTint(trueColor);
                Handles.DrawWireDisc(center, Vector3.forward, radius, 3f);
            }

            Handles.EndGUI();
            if (mystery)
            {
                GUI.Label(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), "?", s_CenteredLabel);
            }
        }

        private void DrawCover(SerializedProperty tube, Rect body)
        {
            var cover = (PalColor)tube.FindPropertyRelative("m_CoverColor").intValue;
            if (cover == PalColor.None)
            {
                return;
            }

            EditorGUI.DrawRect(body, new Color(0.9f, 0.9f, 0.85f, 0.85f));
            float size = Mathf.Min(body.width * 0.6f, 26f);
            EditorGUI.DrawRect(new Rect(body.center.x - size * 0.5f, body.center.y - size * 0.5f, size, size), m_State.GetTint(cover));
        }

        private void DrawGiverDoor(SerializedProperty tube, Rect body)
        {
            float doorHeight = m_State.RimHeight * m_State.Zoom + 6f;
            EditorGUI.DrawRect(new Rect(body.x, body.y, body.width, doorHeight), new Color(0.25f, 0.15f, 0.35f));
            int remaining = tube.FindPropertyRelative("m_GiverQueue").arraySize;
            GUI.Label(new Rect(body.x, body.y - 16f, body.width, 16f), $"x{remaining}", EditorStyles.centeredGreyMiniLabel);
        }

        private void HandleEvents(Rect view, int controlId)
        {
            Event current = Event.current;
            switch (current.type)
            {
                case EventType.ScrollWheel when view.Contains(current.mousePosition):
                    Zoom(current, view);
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

        private void Zoom(Event current, Rect view)
        {
            Vector2 before = ToBoard(current.mousePosition, view);
            m_State.Zoom = Mathf.Clamp(m_State.Zoom * (1f - current.delta.y * 0.05f), k_MinZoom, k_MaxZoom);
            Vector2 after = ToBoard(current.mousePosition, view);
            m_State.Pan += new Vector2(after.x - before.x, before.y - after.y) * m_State.Zoom;
            current.Use();
            GUI.changed = true;
        }

        private void OnMouseDown(Event current, Rect view, int controlId)
        {
            GUIUtility.hotControl = controlId;
            m_DragStartMouse = current.mousePosition;
            if (current.button != 0 || current.alt)
            {
                m_Panning = true;
                m_Dragging = false;
                current.Use();
                return;
            }

            m_Panning = false;
            m_Dragging = true;
            m_DragMoved = false;
            m_DragSlot = -1;
            m_DragStartBoardMouse = ToBoard(current.mousePosition, view);
            SelectAt(current.mousePosition, view);
            current.Use();
        }

        private void SelectAt(Vector2 mouse, Rect view)
        {
            m_DragWasSelected = false;
            m_DragIsExtra = false;
            m_DragTube = -1;
            int tubeIndex = FindTubeAt(mouse, view);
            if (tubeIndex >= 0)
            {
                m_DragWasSelected = m_State.SelectedTube == tubeIndex;
                m_DragTube = tubeIndex;
                m_State.SelectedTube = tubeIndex;
                m_State.ExtraSpotSelected = false;
                SerializedProperty tube = m_State.GetTube(tubeIndex);
                m_DragStartPosition = tube.FindPropertyRelative("m_Position").vector2Value;
                m_DragSlot = FindSlotAt(tube, mouse, view);
                return;
            }

            if (HitExtra(mouse, view))
            {
                m_DragIsExtra = true;
                m_State.SelectedTube = -1;
                m_State.ExtraSpotSelected = true;
                m_DragStartPosition = m_State.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath).vector2Value;
                return;
            }

            m_State.SelectedTube = -1;
            m_State.ExtraSpotSelected = false;
            m_Dragging = false;
        }

        private int FindTubeAt(Vector2 mouse, Rect view)
        {
            for (int tubeIndex = m_State.TubeCount - 1; tubeIndex >= 0; tubeIndex--)
            {
                SerializedProperty tube = m_State.GetTube(tubeIndex);
                int capacity = Mathf.Max(1, tube.FindPropertyRelative("m_Capacity").intValue);
                Rect body = BoardRectToCanvas(tube.FindPropertyRelative("m_Position").vector2Value, capacity, view);
                if (body.Contains(mouse))
                {
                    return tubeIndex;
                }
            }

            return -1;
        }

        private int FindSlotAt(SerializedProperty tube, Vector2 mouse, Rect view)
        {
            int capacity = Mathf.Max(1, tube.FindPropertyRelative("m_Capacity").intValue);
            Vector2 position = tube.FindPropertyRelative("m_Position").vector2Value;
            float reach = m_State.SlotHeight * 0.5f * m_State.Zoom;
            for (int slot = 0; slot < capacity; slot++)
            {
                Vector2 center = SlotCenter(position, slot, view);
                if (Mathf.Abs(mouse.y - center.y) <= reach)
                {
                    return slot;
                }
            }

            return -1;
        }

        private bool HitExtra(Vector2 mouse, Rect view)
        {
            Vector2 spot = m_State.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath).vector2Value;
            Rect ghost = BoardRectToCanvas(spot, m_State.TargetCapacity, view);
            return ghost.Contains(mouse) || Vector2.Distance(ToCanvas(spot, view), mouse) <= k_ExtraMarkerRadius * 1.5f;
        }

        private void OnMouseDrag(Event current, Rect view)
        {
            if (m_Panning)
            {
                m_State.Pan += current.delta;
                current.Use();
                return;
            }

            if (!m_Dragging)
            {
                return;
            }

            if (!m_DragMoved && Vector2.Distance(current.mousePosition, m_DragStartMouse) < k_DragThreshold)
            {
                return;
            }

            m_DragMoved = true;
            Vector2 target = m_DragStartPosition + (ToBoard(current.mousePosition, view) - m_DragStartBoardMouse);
            target = TubeInspectorPanel.SnapIfNeeded(m_State, target);
            ApplyPosition(target);
            current.Use();
        }

        private void ApplyPosition(Vector2 target)
        {
            SerializedProperty property = m_DragIsExtra
                ? m_State.LevelSO.FindProperty(LevelEditorState.k_ExtraSpotPath)
                : m_State.GetTube(m_DragTube).FindPropertyRelative("m_Position");
            if (property.vector2Value == target)
            {
                return;
            }

            property.vector2Value = target;
            m_State.LevelSO.ApplyModifiedProperties();
            m_State.MarkModified(false);
        }

        private void OnMouseUp(Event current)
        {
            GUIUtility.hotControl = 0;
            bool paint = m_Dragging && !m_DragMoved && m_DragWasSelected && m_DragSlot >= 0 && !m_DragIsExtra && m_DragTube >= 0;
            m_Dragging = false;
            m_Panning = false;
            if (paint)
            {
                PaintFromBrush();
            }

            current.Use();
        }

        private void PaintFromBrush()
        {
            SerializedProperty tube = m_State.GetTube(m_DragTube);
            if ((TubeKind)tube.FindPropertyRelative("m_Kind").intValue == TubeKind.Giver)
            {
                return;
            }

            TubeInspectorPanel.PaintSlot(m_State, m_DragTube, m_DragSlot, m_State.PaintColor, m_State.BrushMystery && !m_State.BrushErase);
        }
    }
}
