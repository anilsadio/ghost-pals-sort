using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The brush row: select, the ten Pal colors (with how many of each the level holds) and the eraser.
    public sealed class BrushPanel
    {
        private const float k_Chip = 30f;
        private const float k_Cell = 46f;
        private const int k_ColorCount = 11;

        private static readonly Color s_ChipBack = new Color(0.2f, 0.2f, 0.24f);
        private static readonly Color s_Warning = new Color(1f, 0.45f, 0.4f);

        private static GUIStyle s_Icon;

        private readonly LevelEditorState m_State;
        private readonly int[] m_Tally = new int[k_ColorCount + 1];

        public BrushPanel(LevelEditorState state)
        {
            m_State = state;
        }

        public void Draw()
        {
            LevelEdits.Tally(m_State, m_Tally);
            GUILayout.Label("🎨 Brush", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (ToolCell("👆", "select", m_State.Tool == BrushTool.Select))
                {
                    m_State.Tool = BrushTool.Select;
                }

                GUILayout.Space(6f);
                for (int colorValue = 1; colorValue <= k_ColorCount; colorValue++)
                {
                    ColorCell((PalColor)colorValue);
                }

                GUILayout.Space(6f);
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
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(k_Cell)))
            {
                Rect chip = ChipRect(out Rect cell);
                DrawChip(chip, selected);
                GhostGlyph.Draw(Shrink(chip, 3f), m_State.GetTint(color));
                if (Clicked(cell))
                {
                    m_State.Tool = BrushTool.Paint;
                    m_State.BrushColor = color;
                }

                int have = m_Tally[(int)color];
                int need = have > 0 ? m_State.TargetCapacity : 0;
                Color previous = GUI.contentColor;
                GUI.contentColor = have == need ? previous : s_Warning;
                GUILayout.Label(new GUIContent(have + "/" + need, color.ToString()), EditorStyles.centeredGreyMiniLabel);
                GUI.contentColor = previous;
            }
        }

        private static bool ToolCell(string icon, string label, bool selected)
        {
            if (s_Icon == null)
            {
                s_Icon = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter, fontSize = 17 };
            }

            using (new EditorGUILayout.VerticalScope(GUILayout.Width(k_Cell)))
            {
                Rect chip = ChipRect(out Rect cell);
                DrawChip(chip, selected);
                GUI.Label(chip, icon, s_Icon);
                bool clicked = Clicked(cell);
                GUILayout.Label(label, EditorStyles.centeredGreyMiniLabel);
                return clicked;
            }
        }

        private static Rect ChipRect(out Rect cell)
        {
            cell = GUILayoutUtility.GetRect(k_Cell, k_Chip, GUILayout.Width(k_Cell), GUILayout.Height(k_Chip));
            return new Rect(cell.x + (k_Cell - k_Chip) * 0.5f, cell.y, k_Chip, k_Chip);
        }

        private static void DrawChip(Rect chip, bool selected)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            GUI.DrawTexture(chip, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, s_ChipBack, 0f, 6f);
            if (selected)
            {
                GUI.DrawTexture(Shrink(chip, -3f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Color.white, 2f, 8f);
            }
        }

        private static bool Clicked(Rect rect)
        {
            Event current = Event.current;
            if (current.type != EventType.MouseDown || current.button != 0 || !rect.Contains(current.mousePosition))
            {
                return false;
            }

            current.Use();
            return true;
        }

        private static Rect Shrink(Rect rect, float amount)
        {
            return new Rect(rect.x + amount, rect.y + amount, rect.width - amount * 2f, rect.height - amount * 2f);
        }
    }
}
