using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The brush row: select, the Pal colors (with how many of each the level holds) and the eraser.
    public sealed class BrushPanel
    {
        private const float k_ToolGap = 6f;
        private const float k_ChipCorner = 6f;
        private const float k_SelectionGrow = 3f;
        private const float k_SelectionCorner = 8f;
        private const float k_SelectionWidth = 2f;
        private const float k_GlyphInset = 3f;

        private readonly LevelEditorState m_State;
        private readonly LevelTally m_Tally = new();

        public BrushPanel(LevelEditorState state)
        {
            m_State = state;
        }

        public void Draw()
        {
            m_State.CountPals(m_Tally);
            GUILayout.Label("🎨 Brush", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (ToolCell("👆", "select", m_State.Tool == BrushTool.Select))
                {
                    m_State.Tool = BrushTool.Select;
                }

                GUILayout.Space(k_ToolGap);
                for (int colorIndex = 0; colorIndex < PalColors.Playable.Count; colorIndex++)
                {
                    ColorCell(PalColors.Playable[colorIndex]);
                }

                GUILayout.Space(k_ToolGap);
                if (ToolCell("🧽", "erase", m_State.Tool == BrushTool.Erase))
                {
                    m_State.Tool = BrushTool.Erase;
                }

                GUILayout.FlexibleSpace();
            }

            GUILayout.Label(Help(), EditorStyles.wordWrappedMiniLabel);
        }

        private string Help()
        {
            return m_State.Tool switch
            {
                BrushTool.Select => "👆 Click a ghost to edit it below; click inside a tube next to the ghosts to edit the tube. Drag a tube to move it.",
                BrushTool.Erase => "🧽 Click a ghost to remove it; the ghosts above it drop down.",
                _ => $"Click an empty slot: add a {m_State.BrushColor} ghost on top. Click a ghost: repaint it. Right-click a ghost: "
                    + "remove it. Drag a tube to move it. Numbers: ghosts of that color / target capacity."
            };
        }

        private void ColorCell(PalColor color)
        {
            bool selected = m_State.Tool == BrushTool.Paint && m_State.BrushColor == color;
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(LevelEditorStyles.k_BrushCell)))
            {
                Rect chip = ChipRect(out Rect cell);
                DrawChip(chip, selected);
                GhostGlyph.Draw(EditorDraw.Shrink(chip, k_GlyphInset), m_State.GetTint(color), false);
                if (EditorDraw.LeftClicked(cell))
                {
                    m_State.Tool = BrushTool.Paint;
                    m_State.BrushColor = color;
                }

                int have = m_Tally.CountOf(color);
                int need = m_Tally.Needed(color, m_State.TargetCapacity);
                Color previous = GUI.contentColor;
                GUI.contentColor = have == need ? previous : LevelEditorStyles.Warning;
                GUILayout.Label(new GUIContent(have + "/" + need, color.ToString()), EditorStyles.centeredGreyMiniLabel);
                GUI.contentColor = previous;
            }
        }

        private static bool ToolCell(string icon, string label, bool selected)
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(LevelEditorStyles.k_BrushCell)))
            {
                Rect chip = ChipRect(out Rect cell);
                DrawChip(chip, selected);
                GUI.Label(chip, icon, LevelEditorStyles.ToolIcon);
                bool clicked = EditorDraw.LeftClicked(cell);
                GUILayout.Label(label, EditorStyles.centeredGreyMiniLabel);
                return clicked;
            }
        }

        private static Rect ChipRect(out Rect cell)
        {
            cell = GUILayoutUtility.GetRect(LevelEditorStyles.k_BrushCell, LevelEditorStyles.k_BrushChip, GUILayout.Width(LevelEditorStyles.k_BrushCell), GUILayout.Height(LevelEditorStyles.k_BrushChip));
            return new Rect(cell.x + (LevelEditorStyles.k_BrushCell - LevelEditorStyles.k_BrushChip) * 0.5f, cell.y, LevelEditorStyles.k_BrushChip, LevelEditorStyles.k_BrushChip);
        }

        private static void DrawChip(Rect chip, bool selected)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            EditorDraw.Fill(chip, LevelEditorStyles.BrushChipBack, k_ChipCorner);
            if (selected)
            {
                EditorDraw.Frame(EditorDraw.Grow(chip, k_SelectionGrow), Color.white, k_SelectionWidth, k_SelectionCorner);
            }
        }
    }
}
