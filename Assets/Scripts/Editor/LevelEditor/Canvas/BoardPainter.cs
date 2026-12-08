using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Layout;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Draws the board canvas: grid, phone frame, shelves, Extra spot and tubes with their Pals. Drawing only; it
    // reads the level through the state and the placement from the geometry, and changes nothing.
    public sealed class BoardPainter
    {
        private const string k_GiverArchPath = "Assets/Art/Tubes/PalGiver.png";
        private const float k_GiverTextureWidth = 1052f;
        private const float k_GiverTextureHeight = 1530f;
        private const float k_GiverBorderBottom = 484f;
        private const float k_GiverBorderTop = 1003f;
        private const string k_ShelfTexturePath = "Assets/Art/Board/Shelf.png";
        private const float k_FrameHeightUnits = 12f;
        private const float k_FrameCenterY = 3f;
        private const float k_FrameAspect = 9f / 19.5f;
        private const float k_FrameCornerFraction = 0.08f;
        private const float k_FrameEdgeWidth = 2f;
        private const float k_HudCorner = 4f;
        private const float k_FrameCaptionHeight = 18f;
        private const float k_FrameCaptionPadding = 40f;
        private const float k_HintHeight = 16f;
        private const float k_HintMargin = 8f;
        private const float k_TubeCornerFraction = 0.32f;
        private const float k_BoundRingWidth = 3f;
        private const float k_SlotInsetFraction = 0.18f;
        private const float k_SlotCornerFraction = 0.32f;
        private const float k_SlotSelectionGrow = 2f;
        private const float k_SlotSelectionWidth = 2.5f;
        private const float k_SlotSelectionCornerFraction = 0.3f;
        private const float k_HoverRingGrow = 1f;
        private const float k_HoverRingWidth = 2f;
        private const float k_GhostPreviewAlpha = 0.45f;
        private const float k_MinBasePixels = 4f;
        private const float k_MaxChipSize = 26f;
        private const float k_ChipTop = 6f;
        private const float k_ChipCornerFraction = 0.25f;
        private const float k_ChipEdgeWidth = 1.5f;
        private const float k_ClothLabelHeight = 14f;
        private const float k_ArchCorner = 8f;
        private const float k_ShelfSelectionGrow = 4f;

        // Shelf.png: the rounded ends are the left/right 9-slice borders (same as the sprite import).
        private const float k_ShelfBorder = 100f;
        private const float k_EdgeWidthPerZoom = 0.03f;
        private const float k_LabelGap = 2f;
        private const float k_ExtraLabelPadding = 20f;
        private const float k_ExtraFrameCaptionGap = 2f;

        private const int k_CachedGiverTitles = 32;
        private const string k_Hint = "Wheel: zoom · right/middle-drag: pan · drag a tube or shelf to move it";
        private const string k_CoveredLabel = "covered";
        private const string k_ExtraLabel = "➕ EXTRA";
        private const string k_ReserveTitle = "🅿️ Reserve";
        private const string k_ColorTubeTitle = "Color tube";
        private const string k_HudLabel = "HUD";

        private static Texture2D s_ShelfTexture;
        private static Texture2D s_GiverArch;
        private static readonly string[] s_IndexLabels = new string[BoardLayout.k_MaxTubes];
        private static readonly string[] s_GiverTitles = new string[k_CachedGiverTitles];

        private readonly LevelEditorState m_State;
        private readonly CanvasBoardGeometry m_Geometry;
        private readonly RuntimeFrame m_Frame;
        private readonly RuntimeFrame m_ExtraFrame;

        private CanvasTransform m_Transform;
        private int m_HoverTube = TubeIds.k_NoTube;
        private int m_HoverSlot = -1;

        public BoardPainter(LevelEditorState state, CanvasBoardGeometry geometry, RuntimeFrame frame, RuntimeFrame extraFrame)
        {
            m_State = state;
            m_Geometry = geometry;
            m_Frame = frame;
            m_ExtraFrame = extraFrame;
        }

        public void Paint(Rect view, CanvasTransform transform, int hoverTube, int hoverSlot)
        {
            m_Transform = transform;
            m_HoverTube = hoverTube;
            m_HoverSlot = hoverSlot;
            EditorGUI.DrawRect(view, LevelEditorStyles.Background);
            DrawGrid(view);
            DrawFrame();
            DrawShelves();
            DrawExtraSpot();
            for (int tubeIndex = 0; tubeIndex < m_State.TubeCount; tubeIndex++)
            {
                DrawTube(tubeIndex);
            }

            GUI.Label(new Rect(k_HintMargin, view.height - k_HintHeight - 2f, view.width - k_HintMargin * 2f, k_HintHeight), k_Hint, EditorStyles.miniLabel);
        }

        private static Texture2D GiverArch()
        {
            if (s_GiverArch == null)
            {
                s_GiverArch = AssetDatabase.LoadAssetAtPath<Texture2D>(k_GiverArchPath);
            }

            return s_GiverArch;
        }

        private void DrawGrid(Rect view)
        {
            Vector2 min = m_Transform.ToBoard(new Vector2(0f, view.height));
            Vector2 max = m_Transform.ToBoard(new Vector2(view.width, 0f));
            Handles.BeginGUI();
            for (int x = Mathf.FloorToInt(min.x); x <= Mathf.CeilToInt(max.x); x++)
            {
                Handles.color = x == 0 ? LevelEditorStyles.Axis : LevelEditorStyles.Grid;
                Handles.DrawLine(m_Transform.ToCanvas(new Vector2(x, min.y)), m_Transform.ToCanvas(new Vector2(x, max.y)));
            }

            for (int y = Mathf.FloorToInt(min.y); y <= Mathf.CeilToInt(max.y); y++)
            {
                Handles.color = y == 0 ? LevelEditorStyles.Axis : LevelEditorStyles.Grid;
                Handles.DrawLine(m_Transform.ToCanvas(new Vector2(min.x, y)), m_Transform.ToCanvas(new Vector2(max.x, y)));
            }

            Handles.EndGUI();
        }

        // The phone screen as the game will show this board: BoardLayout.FitBoard, the same fit the runtime uses, mapped
        // back into level space. The dotted outline is the refit after the Extra tube booster adds its tube.
        private void DrawFrame()
        {
            if (!m_Frame.Compute(m_State, false))
            {
                DrawStaticFrame();
                return;
            }

            Rect screen = m_Transform.ToCanvas(m_Frame.Screen);
            float radius = Mathf.Min(screen.width, screen.height) * k_FrameCornerFraction;
            EditorDraw.Fill(screen, LevelEditorStyles.FrameFill, radius);
            Rect hudTop = m_Transform.ToCanvas(m_Frame.HudTop);
            Rect hudBottom = m_Transform.ToCanvas(m_Frame.HudBottom);
            EditorDraw.Fill(hudTop, LevelEditorStyles.HudBand, k_HudCorner);
            EditorDraw.Fill(hudBottom, LevelEditorStyles.HudBand, k_HudCorner);
            GUI.Label(hudTop, k_HudLabel, EditorStyles.centeredGreyMiniLabel);
            GUI.Label(hudBottom, k_HudLabel, EditorStyles.centeredGreyMiniLabel);
            EditorDraw.Frame(screen, LevelEditorStyles.FrameEdge, k_FrameEdgeWidth, radius);
            GUI.Label(new Rect(screen.x - k_FrameCaptionPadding, screen.y - k_FrameCaptionHeight, screen.width + k_FrameCaptionPadding * 2f, k_FrameCaptionHeight),
                $"iPhone at runtime · board ×{m_Frame.Scale:0.00}", EditorStyles.centeredGreyMiniLabel);

            if (m_ExtraFrame.Compute(m_State, true) && m_ExtraFrame.Screen != m_Frame.Screen)
            {
                Rect extra = m_Transform.ToCanvas(m_ExtraFrame.Screen);
                Handles.BeginGUI();
                Handles.color = LevelEditorStyles.ExtraFrame;
                EditorDraw.DottedRect(extra);
                Handles.EndGUI();
                GUI.Label(new Rect(extra.x - k_FrameCaptionPadding, extra.yMax + k_ExtraFrameCaptionGap, extra.width + k_FrameCaptionPadding * 2f, LevelEditorStyles.k_TubeLabelHeight),
                    $"after ➕ Extra · ×{m_ExtraFrame.Scale:0.00}", EditorStyles.centeredGreyMiniLabel);
            }
        }

        private void DrawStaticFrame()
        {
            float width = k_FrameHeightUnits * k_FrameAspect;
            Rect frame = m_Transform.ToCanvas(new Rect(-width * 0.5f, k_FrameCenterY - k_FrameHeightUnits * 0.5f, width, k_FrameHeightUnits));
            float radius = Mathf.Min(frame.width, frame.height) * k_FrameCornerFraction;
            EditorDraw.Fill(frame, LevelEditorStyles.FrameFill, radius);
            EditorDraw.Frame(frame, LevelEditorStyles.FrameEdge, k_FrameEdgeWidth, radius);
            GUI.Label(new Rect(frame.x, frame.y - k_FrameCaptionHeight, frame.width, k_FrameCaptionHeight),
                "iPhone 9:19.5 (add tubes to see the runtime fit)", EditorStyles.centeredGreyMiniLabel);
        }

        private void DrawShelves()
        {
            if (s_ShelfTexture == null)
            {
                s_ShelfTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(k_ShelfTexturePath);
            }

            for (int shelfIndex = 0; shelfIndex < m_State.ShelfCount; shelfIndex++)
            {
                Rect rect = m_Geometry.ShelfRect(shelfIndex);
                if (s_ShelfTexture != null)
                {
                    DrawShelfSliced(rect, s_ShelfTexture);
                }
                else
                {
                    EditorDraw.Fill(rect, LevelEditorStyles.ShelfFallback, 0f);
                }

                if (shelfIndex == m_State.SelectedShelf)
                {
                    EditorDraw.Frame(EditorDraw.Grow(rect, k_ShelfSelectionGrow), LevelEditorStyles.Selection, LevelEditorStyles.k_SelectionWidth, k_ShelfSelectionGrow);
                }
            }
        }

        private void DrawExtraSpot()
        {
            float radius = LevelEditorStyles.k_ExtraMarkerRadius;
            Rect area = m_Geometry.ExtraArea;
            Vector2 marker = m_Geometry.ExtraMarker;
            Handles.BeginGUI();
            Handles.color = m_State.ExtraSpotSelected ? LevelEditorStyles.Selection : LevelEditorStyles.Extra;
            EditorDraw.DottedRect(area);
            Vector3[] diamond =
            {
                marker + new Vector2(0f, -radius),
                marker + new Vector2(radius, 0f),
                marker + new Vector2(0f, radius),
                marker + new Vector2(-radius, 0f)
            };
            Handles.DrawSolidRectangleWithOutline(diamond, LevelEditorStyles.Extra, Color.white);
            Handles.EndGUI();
            GUI.Label(new Rect(area.x - k_ExtraLabelPadding, area.yMin - LevelEditorStyles.k_TubeLabelHeight, area.width + k_ExtraLabelPadding * 2f, LevelEditorStyles.k_TubeLabelHeight),
                k_ExtraLabel, LevelEditorStyles.TubeLabel);
        }

        private void DrawTube(int tubeIndex)
        {
            SerializedTube tube = m_State.GetTube(tubeIndex);
            ITubeShape shape = TubeShapes.For(tube.Kind);
            Rect body = m_Geometry.TubeRect(tubeIndex);
            bool selected = tubeIndex == m_State.SelectedTube && m_State.SelectedSlot < 0;
            float radius;
            float ringRadius;
            float hoverRadius;
            if (shape.Body == TubeBody.Arch)
            {
                radius = k_ArchCorner;
                ringRadius = k_ArchCorner;
                hoverRadius = k_ArchCorner;
                DrawArch(tube, tubeIndex, body);
            }
            else
            {
                radius = body.width * k_TubeCornerFraction;
                ringRadius = radius + LevelEditorStyles.k_BorderGrow;
                hoverRadius = radius + LevelEditorStyles.k_HoverGrow;
                DrawGlass(tube, tubeIndex, body, radius);
            }

            if (selected)
            {
                EditorDraw.Frame(EditorDraw.Grow(body, LevelEditorStyles.k_BorderGrow), LevelEditorStyles.Selection, LevelEditorStyles.k_SelectionWidth, ringRadius);
            }
            else if (tubeIndex == m_HoverTube)
            {
                EditorDraw.Frame(EditorDraw.Grow(body, LevelEditorStyles.k_HoverGrow), LevelEditorStyles.TubeHover, k_HoverRingWidth, hoverRadius);
            }

            string title = TubeTitle(tube);
            if (title != null)
            {
                GUI.Label(new Rect(body.x - LevelEditorStyles.k_TubeLabelPadding, body.yMin - LevelEditorStyles.k_TubeLabelHeight - k_LabelGap,
                    body.width + LevelEditorStyles.k_TubeLabelPadding * 2f, LevelEditorStyles.k_TubeLabelHeight), title, LevelEditorStyles.TubeLabel);
            }

            GUI.Label(new Rect(body.x - LevelEditorStyles.k_IndexLabelPadding, body.yMax + k_LabelGap,
                body.width + LevelEditorStyles.k_IndexLabelPadding * 2f, LevelEditorStyles.k_TubeLabelHeight), IndexLabel(tubeIndex), LevelEditorStyles.TubeLabel);
        }

        private void DrawGlass(SerializedTube tube, int tubeIndex, Rect body, float radius)
        {
            TubeKind kind = tube.Kind;
            EditorDraw.Fill(body, LevelEditorStyles.Glass(kind), radius);
            DrawBase(tube, body, radius);
            EditorDraw.Frame(body, LevelEditorStyles.Edge(kind), Mathf.Max(LevelEditorStyles.k_MinEdgeWidth, m_Transform.Zoom * k_EdgeWidthPerZoom), radius);
            DrawSlots(tube, tubeIndex);
            DrawCover(tube, body, radius);
        }

        private void DrawArch(SerializedTube tube, int tubeIndex, Rect body)
        {
            Texture2D arch = GiverArch();
            if (arch != null)
            {
                DrawArchSliced(body, arch);
            }
            else
            {
                EditorDraw.Fill(body, LevelEditorStyles.ArchFallback, k_ArchCorner);
            }

            DrawSlots(tube, tubeIndex);
        }

        // The arch texture in three bands: the base and the top block keep their width-scaled size, the pillar band
        // between them stretches to fill the arch rect (mirrors the sprite's 9-slice border in the game).
        private static void DrawArchSliced(Rect body, Texture2D arch)
        {
            float scale = body.width / k_GiverTextureWidth;
            float bottomHeight = Mathf.Min(k_GiverBorderBottom * scale, body.height);
            float topHeight = Mathf.Min(k_GiverBorderTop * scale, body.height - bottomHeight);
            float middleHeight = body.height - bottomHeight - topHeight;
            float bottomV = k_GiverBorderBottom / k_GiverTextureHeight;
            float topV = 1f - k_GiverBorderTop / k_GiverTextureHeight;
            GUI.DrawTextureWithTexCoords(new Rect(body.x, body.yMax - bottomHeight, body.width, bottomHeight), arch, new Rect(0f, 0f, 1f, bottomV));
            GUI.DrawTextureWithTexCoords(new Rect(body.x, body.y + topHeight, body.width, middleHeight), arch, new Rect(0f, bottomV, 1f, topV - bottomV));
            GUI.DrawTextureWithTexCoords(new Rect(body.x, body.y, body.width, topHeight), arch, new Rect(0f, topV, 1f, 1f - topV));
        }

        // Three slices: the rounded ends keep their texture scale (set by the rect height), the middle stretches.
        private static void DrawShelfSliced(Rect rect, Texture2D shelf)
        {
            float endWidth = Mathf.Min(k_ShelfBorder * rect.height / shelf.height, rect.width * 0.5f);
            float endU = k_ShelfBorder / shelf.width;
            GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, endWidth, rect.height), shelf, new Rect(0f, 0f, endU, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(rect.x + endWidth, rect.y, rect.width - endWidth * 2f, rect.height), shelf, new Rect(endU, 0f, 1f - endU * 2f, 1f));
            GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - endWidth, rect.y, endWidth, rect.height), shelf, new Rect(1f - endU, 0f, endU, 1f));
        }

        // Cached so a repaint does not build a string per tube.
        private static string IndexLabel(int tubeIndex)
        {
            if (tubeIndex >= s_IndexLabels.Length)
            {
                return "#" + tubeIndex;
            }

            return s_IndexLabels[tubeIndex] ??= "#" + tubeIndex;
        }

        private static string GiverTitle(int queueCount)
        {
            if (queueCount >= s_GiverTitles.Length)
            {
                return "🎁 Giver ×" + queueCount;
            }

            return s_GiverTitles[queueCount] ??= "🎁 Giver ×" + queueCount;
        }

        private static string TubeTitle(SerializedTube tube)
        {
            switch (tube.Kind)
            {
                case TubeKind.Reserve:
                    return k_ReserveTitle;
                case TubeKind.Giver:
                    return GiverTitle(tube.GiverQueue.arraySize);
                default:
                    // A plain tube needs no title; a color tube says so (its color rings the glass).
                    return tube.BoundColor != PalColor.None ? k_ColorTubeTitle : null;
            }
        }

        private void DrawBase(SerializedTube tube, Rect body, float radius)
        {
            float baseHeight = Mathf.Max(k_MinBasePixels, m_State.BaseHeight * m_Transform.Zoom);
            var baseRect = new Rect(body.x, body.yMax - baseHeight, body.width, baseHeight);
            PalColor bound = tube.BoundColor;
            EditorDraw.Fill(baseRect, bound != PalColor.None ? m_State.GetTint(bound) : LevelEditorStyles.TubeBase, Mathf.Min(radius, baseHeight * 0.5f));
            if (bound != PalColor.None)
            {
                // A color tube: its color also rings the glass.
                EditorDraw.Frame(body, m_State.GetTint(bound), k_BoundRingWidth, radius);
            }
        }

        private void DrawSlots(SerializedTube tube, int tubeIndex)
        {
            int capacity = tube.Capacity;
            int shown = tube.ShownCount;
            for (int slot = 0; slot < capacity; slot++)
            {
                Rect rect = m_Geometry.SlotRect(tubeIndex, slot);
                if (slot >= shown)
                {
                    EditorDraw.Fill(EditorDraw.Shrink(rect, rect.width * k_SlotInsetFraction), LevelEditorStyles.EmptySlot, rect.width * k_SlotCornerFraction);
                    continue;
                }

                DrawPal(rect, tube.EntryAt(slot), 1f);
                if (tubeIndex == m_State.SelectedTube && slot == m_State.SelectedSlot)
                {
                    EditorDraw.Frame(EditorDraw.Grow(rect, k_SlotSelectionGrow), LevelEditorStyles.Selection, k_SlotSelectionWidth, rect.width * k_SlotSelectionCornerFraction);
                }
            }

            if (tubeIndex != m_HoverTube || m_HoverSlot < 0)
            {
                return;
            }

            // Hover feedback: what a click would do.
            if (m_HoverSlot < shown)
            {
                Rect hovered = m_Geometry.SlotRect(tubeIndex, m_HoverSlot);
                Color ring = m_State.Tool == BrushTool.Erase ? LevelEditorStyles.EraseHover : LevelEditorStyles.Hover;
                EditorDraw.Frame(EditorDraw.Grow(hovered, k_HoverRingGrow), ring, k_HoverRingWidth, hovered.width * k_SlotSelectionCornerFraction);
            }
            else if (m_State.Tool == BrushTool.Paint && tube.CanAdd && shown < capacity)
            {
                GhostGlyph.Draw(m_Geometry.SlotRect(tubeIndex, shown), m_State.GetTint(m_State.BrushColor), false, k_GhostPreviewAlpha);
            }
        }

        private void DrawPal(Rect rect, SerializedEntry entry, float alpha)
        {
            GhostGlyph.Draw(rect, m_State.GetTint(entry.Color), entry.IsMystery, alpha);
        }

        private void DrawCover(SerializedTube tube, Rect body, float radius)
        {
            PalColor cover = tube.CoverColor;
            if (cover == PalColor.None)
            {
                return;
            }

            // Semi-transparent cloth so the Pals underneath stay editable.
            EditorDraw.Fill(body, LevelEditorStyles.Cloth, radius);
            float size = Mathf.Min(body.width * 0.55f, k_MaxChipSize);
            var chip = new Rect(body.center.x - size * 0.5f, body.y + k_ChipTop, size, size);
            EditorDraw.Fill(chip, m_State.GetTint(cover), size * k_ChipCornerFraction);
            EditorDraw.Frame(chip, LevelEditorStyles.ClothChipEdge, k_ChipEdgeWidth, size * k_ChipCornerFraction);
            GUI.Label(new Rect(body.x - LevelEditorStyles.k_IndexLabelPadding, chip.yMax + 1f, body.width + LevelEditorStyles.k_IndexLabelPadding * 2f, k_ClothLabelHeight),
                k_CoveredLabel, LevelEditorStyles.ClothLabel);
        }
    }
}
