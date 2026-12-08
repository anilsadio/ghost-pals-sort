using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The selected shelf: its position and a remove button.
    public sealed class ShelfInspector
    {
        private const float k_TitleWidth = 60f;
        private const float k_RemoveWidth = 80f;

        private readonly LevelEditorState m_State;
        private readonly LevelEditCommands m_Commands;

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

            GUILayout.Label("Decoration under the tubes: the top-center sits at this position. Drag it on the board to move.",
                EditorStyles.wordWrappedMiniLabel);
        }
    }
}
