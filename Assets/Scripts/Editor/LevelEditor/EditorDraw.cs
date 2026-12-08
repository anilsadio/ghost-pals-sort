using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // Drawing and hit helpers shared by the canvas and the panels (IMGUI, rounded rects from the white texture).
    public static class EditorDraw
    {
        private const float k_DotSpacing = 4f;
        private const float k_SwatchPadding = 2f;
        private const float k_SwatchRingCorner = 5f;
        private const float k_SwatchRingWidth = 2f;

        public static void Fill(Rect rect, Color color, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        public static void Frame(Rect rect, Color color, float width, float radius)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, width, radius);
        }

        public static Rect Grow(Rect rect, float amount)
        {
            return new Rect(rect.x - amount, rect.y - amount, rect.width + amount * 2f, rect.height + amount * 2f);
        }

        public static Rect Shrink(Rect rect, float amount)
        {
            return Grow(rect, -amount);
        }

        // Call between Handles.BeginGUI and EndGUI with Handles.color set.
        public static void DottedRect(Rect rect)
        {
            Handles.DrawDottedLine(new Vector3(rect.xMin, rect.yMin), new Vector3(rect.xMax, rect.yMin), k_DotSpacing);
            Handles.DrawDottedLine(new Vector3(rect.xMax, rect.yMin), new Vector3(rect.xMax, rect.yMax), k_DotSpacing);
            Handles.DrawDottedLine(new Vector3(rect.xMax, rect.yMax), new Vector3(rect.xMin, rect.yMax), k_DotSpacing);
            Handles.DrawDottedLine(new Vector3(rect.xMin, rect.yMax), new Vector3(rect.xMin, rect.yMin), k_DotSpacing);
        }

        // A left click inside the rect this event; consumes it.
        public static bool LeftClicked(Rect rect)
        {
            Event current = Event.current;
            if (current.type != EventType.MouseDown || current.button != 0 || !rect.Contains(current.mousePosition))
            {
                return false;
            }

            current.Use();
            return true;
        }

        // A color chip in the current layout row. A transparent color draws the "none" chip. True when a not yet
        // selected swatch was clicked.
        public static bool ColorSwatch(Color color, bool selected, string tooltip)
        {
            float size = LevelEditorStyles.k_Swatch;
            Rect rect = GUILayoutUtility.GetRect(size + 4f, size, GUILayout.Width(size + 4f), GUILayout.Height(size));
            var chip = new Rect(rect.x + k_SwatchPadding, rect.y, size, size);
            if (Event.current.type == EventType.Repaint)
            {
                bool none = color.a <= 0f;
                Fill(chip, none ? LevelEditorStyles.SwatchNone : color, LevelEditorStyles.k_SwatchCorner);
                if (none)
                {
                    GUI.Label(chip, "∅", EditorStyles.centeredGreyMiniLabel);
                }

                if (selected)
                {
                    Frame(Grow(chip, k_SwatchPadding), Color.white, k_SwatchRingWidth, k_SwatchRingCorner);
                }
            }

            GUI.Label(chip, new GUIContent(string.Empty, tooltip));
            return !selected && LeftClicked(chip);
        }
    }
}
