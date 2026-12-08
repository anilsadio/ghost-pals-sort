using GhostPalsSort.Logic.Model;
using UnityEditor;
using UnityEngine;

namespace GhostPalsSort.Editor.LevelEditor
{
    // What is selected on the board. It only chooses which inspector draws: the extra spot, a shelf, a ghost, or a
    // tube (and for a giver its queue).
    public sealed class SelectionPanel
    {
        private const string k_NothingSelectedHelp = "👆 Click a ghost to edit the ghost, or click inside a tube next to the ghosts to edit the tube "
            + "(the 👆 brush selects without painting).";

        private readonly LevelEditorState m_State;
        private readonly ExtraSpotInspector m_ExtraSpot;
        private readonly ShelfInspector m_Shelf;
        private readonly PalInspector m_Pal;
        private readonly TubeInspector m_Tube;
        private readonly GiverInspector m_Giver;

        public SelectionPanel(LevelEditorState state, LevelEditCommands commands, BrushApplier brush)
        {
            m_State = state;
            m_ExtraSpot = new ExtraSpotInspector(state, commands);
            m_Shelf = new ShelfInspector(state, commands);
            m_Pal = new PalInspector(state, commands);
            m_Tube = new TubeInspector(state, commands);
            m_Giver = new GiverInspector(state, commands, brush);
        }

        // Either the selected ghost's states or the selected tube's states, never both.
        public void Draw()
        {
            GUILayout.Label("🧩 States", EditorStyles.boldLabel);
            if (m_State.ExtraSpotSelected)
            {
                m_ExtraSpot.Draw();
                return;
            }

            if (m_State.HasSelectedShelf)
            {
                m_Shelf.Draw(m_State.SelectedShelf);
                return;
            }

            if (!m_State.HasSelectedTube)
            {
                GUILayout.Label(k_NothingSelectedHelp, EditorStyles.wordWrappedMiniLabel);
                return;
            }

            int tubeIndex = m_State.SelectedTube;
            if (m_State.SelectedSlot >= 0 && m_State.SelectedSlot < m_State.GetTube(tubeIndex).EntryCount)
            {
                m_Pal.Draw(tubeIndex);
                return;
            }

            m_Tube.Draw(tubeIndex);
            if (m_State.HasSelectedTube && m_State.GetTube(tubeIndex).Kind == TubeKind.Giver)
            {
                m_Giver.Draw(tubeIndex);
            }
        }
    }
}
