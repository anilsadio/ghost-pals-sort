using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The selected Extra tube spot: where the booster tube appears.
    public sealed class ExtraSpotInspector
    {
        private readonly LevelEditorState m_State;
        private readonly LevelEditCommands m_Commands;

        public ExtraSpotInspector(LevelEditorState state, LevelEditCommands commands)
        {
            m_State = state;
            m_Commands = commands;
        }

        public void Draw()
        {
            GUILayout.Label("➕ Extra tube spot: where the booster tube appears. Drag the green diamond to move it.", EditorStyles.wordWrappedMiniLabel);
            EditorGUI.BeginChangeCheck();
            Vector2 value = EditorGUILayout.Vector2Field("Position", m_State.ExtraSpotProperty.vector2Value);
            if (EditorGUI.EndChangeCheck())
            {
                m_Commands.MoveExtraSpot(value);
            }
        }
    }
}
