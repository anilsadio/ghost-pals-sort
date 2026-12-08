using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // The selected ghost: its color, mystery flag, and shortcuts to its tube.
    public sealed class PalInspector
    {
        private const float k_SelectTubeWidth = 120f;
        private const float k_RemoveWidth = 110f;
        private const float k_MysteryToggleWidth = 110f;

        private readonly LevelEditorState m_State;
        private readonly LevelEditCommands m_Commands;

        public PalInspector(LevelEditorState state, LevelEditCommands commands)
        {
            m_State = state;
            m_Commands = commands;
        }

        public void Draw(int tubeIndex)
        {
            SerializedTube tube = m_State.GetTube(tubeIndex);
            int slot = m_State.SelectedSlot;
            if (slot < 0 || slot >= tube.EntryCount)
            {
                return;
            }

            SerializedEntry entry = tube.EntryAt(slot);
            PalColor color = entry.Color;
            bool mystery = entry.IsMystery;
            DrawSummary(tubeIndex, slot, tube.Kind == TubeKind.Giver, color, mystery);
            DrawColors(tubeIndex, slot, color);
            DrawMystery(tubeIndex, slot, mystery);
        }

        private void DrawSummary(int tubeIndex, int slot, bool giver, PalColor color, bool mystery)
        {
            string where = giver ? $"queue position {slot + 1} · giver #{tubeIndex}" : $"slot {slot + 1} from the bottom · tube #{tubeIndex}";
            using (new EditorGUILayout.HorizontalScope())
            {
                Rect icon = GUILayoutUtility.GetRect(LevelEditorStyles.k_GhostIcon, LevelEditorStyles.k_GhostIcon,
                    GUILayout.Width(LevelEditorStyles.k_GhostIcon), GUILayout.Height(LevelEditorStyles.k_GhostIcon));
                GhostGlyph.Draw(icon, m_State.GetTint(color), mystery);
                GUILayout.Label($"👻 {color} ghost · {where}", EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("🧪 Select its tube", EditorStyles.miniButtonLeft, GUILayout.Width(k_SelectTubeWidth)))
                {
                    m_State.SelectTube(tubeIndex, -1);
                    GUIUtility.ExitGUI();
                }

                if (GUILayout.Button("🗑️ Remove ghost", EditorStyles.miniButtonRight, GUILayout.Width(k_RemoveWidth)))
                {
                    m_Commands.RemoveEntry(tubeIndex, slot);
                    m_State.SelectTube(tubeIndex, -1);
                    GUIUtility.ExitGUI();
                }
            }
        }

        private void DrawColors(int tubeIndex, int slot, PalColor current)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Color", GUILayout.Width(LevelEditorStyles.k_LabelWidth));
                for (int colorIndex = 0; colorIndex < PalColors.Playable.Count; colorIndex++)
                {
                    PalColor swatch = PalColors.Playable[colorIndex];
                    if (EditorDraw.ColorSwatch(m_State.GetTint(swatch), swatch == current, swatch.ToString()))
                    {
                        m_Commands.SetEntryColor(tubeIndex, slot, swatch);
                        GUIUtility.ExitGUI();
                    }
                }

                GUILayout.FlexibleSpace();
            }
        }

        private void DrawMystery(int tubeIndex, int slot, bool mystery)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (EditorGUILayout.ToggleLeft("❓ Mystery", mystery, GUILayout.Width(k_MysteryToggleWidth)) != mystery)
                {
                    m_Commands.SetMystery(tubeIndex, slot, !mystery);
                    GUIUtility.ExitGUI();
                }

                GUILayout.Label("❓ mystery: hidden (grey) until it reaches the top of its tube, then shows its color.", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
            }
        }
    }
}
