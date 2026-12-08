using GhostPalsSort.Config;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The selected shelf: its position, width (1 = the natural look, up to 4x) and a remove button.
    public sealed class ShelfInspector
    {
        private const float k_TitleWidth = 60f;
        private const float k_RemoveWidth = 80f;

        private readonly LevelEditorState m_State;
        private readonly LevelEditCommands m_Commands;
        private int m_WidthUndoGroup = -1;

        public ShelfInspector(LevelEditorState state, LevelEditCommands commands)
        {
            m_State = state;
            m_Commands = commands;
        }

        public void Draw(int shelfIndex)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Shelf #" + shelfIndex, EditorStyles.miniBoldLabel, GUILayout.Width(k_TitleWidth));
                EditorGUI.BeginChangeCheck();
                Vector2 typed = EditorGUILayout.Vector2Field(GUIContent.none, m_State.GetShelf(shelfIndex).vector2Value, GUILayout.Width(LevelEditorStyles.k_VectorFieldWidth));
                if (EditorGUI.EndChangeCheck())
                {
                    m_Commands.MoveShelf(shelfIndex, typed);
                }

                GUILayout.FlexibleSpace();
                if (GUILayout.Button("🗑️ Remove", EditorStyles.miniButton, GUILayout.Width(k_RemoveWidth)))
                {
                    m_Commands.RemoveShelf(shelfIndex);
                    GUIUtility.ExitGUI();
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Width", EditorStyles.miniLabel, GUILayout.Width(k_TitleWidth));
                EditorGUI.BeginChangeCheck();
                float width = EditorGUILayout.Slider(m_State.GetShelfWidth(shelfIndex), BoardLayoutConfig.k_MinShelfWidth, BoardLayoutConfig.k_MaxShelfWidth);
                if (EditorGUI.EndChangeCheck())
                {
                    // One slider drag is one undo step: the group opens on the first change and closes once the mouse is released.
                    if (m_WidthUndoGroup < 0)
                    {
                        m_WidthUndoGroup = m_Commands.BeginDragGroup();
                    }

                    m_Commands.SetShelfWidth(shelfIndex, width);
                }

                if (m_WidthUndoGroup >= 0 && GUIUtility.hotControl == 0 && Event.current.type == EventType.Repaint)
                {
                    m_Commands.EndDragGroup(m_WidthUndoGroup, LevelEditCommands.k_SetShelfWidthName);
                    m_WidthUndoGroup = -1;
                }
            }

            GUILayout.Label("Decoration under the tubes: the top-center sits at this position. Drag it on the board to move.",
                EditorStyles.wordWrappedMiniLabel);
        }
    }
}
