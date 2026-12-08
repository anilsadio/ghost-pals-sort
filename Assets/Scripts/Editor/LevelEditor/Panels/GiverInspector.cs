using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // A selected giver's queue, first out on the left. Click a ghost to apply the brush; right-click removes it;
    // the plus button adds one at the end.
    public sealed class GiverInspector
    {
        private const float k_SelectionWidth = 2f;
        private const float k_SelectionCorner = 6f;

        private readonly LevelEditorState m_State;
        private readonly LevelEditCommands m_Commands;
        private readonly BrushApplier m_Brush;
        private readonly GUIContent m_AddContent = new();

        private PalColor m_AddColor;

        public GiverInspector(LevelEditorState state, LevelEditCommands commands, BrushApplier brush)
        {
            m_State = state;
            m_Commands = commands;
            m_Brush = brush;
        }

        public void Draw(int tubeIndex)
        {
            SerializedTube tube = m_State.GetTube(tubeIndex);
            int count = tube.EntryCount;
            float chip = LevelEditorStyles.k_QueueChip;
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent("Queue (" + count + ")", "First ghost comes out first."), GUILayout.Width(LevelEditorStyles.k_LabelWidth));
                for (int entryIndex = 0; entryIndex < count; entryIndex++)
                {
                    Rect rect = GUILayoutUtility.GetRect(chip, chip, GUILayout.Width(chip), GUILayout.Height(chip));
                    SerializedEntry entry = tube.EntryAt(entryIndex);
                    GhostGlyph.Draw(rect, m_State.GetTint(entry.Color), entry.IsMystery);
                    if (entryIndex == m_State.SelectedSlot && Event.current.type == EventType.Repaint)
                    {
                        EditorDraw.Frame(rect, LevelEditorStyles.Selection, k_SelectionWidth, k_SelectionCorner);
                    }

                    if (HandleEntryClick(rect, tubeIndex, entryIndex))
                    {
                        GUIUtility.ExitGUI();
                    }
                }

                if (GUILayout.Button(AddContent(), GUILayout.Width(chip), GUILayout.Height(chip)))
                {
                    m_State.SelectSlot(m_Commands.AddEntry(tubeIndex, m_State.BrushColor));
                    GUIUtility.ExitGUI();
                }

                GUILayout.FlexibleSpace();
            }
        }

        // Rebuilt only when the brush color changes.
        private GUIContent AddContent()
        {
            if (m_AddColor != m_State.BrushColor || m_AddContent.text.Length == 0)
            {
                m_AddColor = m_State.BrushColor;
                m_AddContent.text = "➕";
                m_AddContent.tooltip = "Add a " + m_AddColor + " ghost at the end of the queue.";
            }

            return m_AddContent;
        }

        private bool HandleEntryClick(Rect rect, int tubeIndex, int entryIndex)
        {
            Event current = Event.current;
            if (current.type != EventType.MouseDown || !rect.Contains(current.mousePosition))
            {
                return false;
            }

            current.Use();
            if (current.button == 1)
            {
                m_Commands.RemoveEntry(tubeIndex, entryIndex);
                m_State.SelectSlot(-1);
                return true;
            }

            m_State.SelectSlot(m_Brush.ApplyToEntry(tubeIndex, entryIndex));
            return true;
        }
    }
}
