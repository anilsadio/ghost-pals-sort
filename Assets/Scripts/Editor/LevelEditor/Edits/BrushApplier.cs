using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Editor.LevelEditor
{
    // What a click does with the current brush: paint or add a Pal, erase one, or just select it.
    public sealed class BrushApplier
    {
        private const int k_NoEntry = -1;

        private readonly LevelEditorState m_State;
        private readonly LevelEditCommands m_Commands;

        public BrushApplier(LevelEditorState state, LevelEditCommands commands)
        {
            m_State = state;
            m_Commands = commands;
        }

        // A click on a board slot. A slot past the shown Pals means "add on top". Returns the entry to select
        // afterwards, or -1.
        public int ApplyToSlot(int tubeIndex, int slot)
        {
            SerializedTube tube = m_State.GetTube(tubeIndex);
            int entryIndex = slot < tube.ShownCount ? slot : tube.EntryCount;
            return ApplyToEntry(tubeIndex, entryIndex);
        }

        // The brush on one entry of a tube; an index past the last entry means "add on top".
        public int ApplyToEntry(int tubeIndex, int entryIndex)
        {
            SerializedTube tube = m_State.GetTube(tubeIndex);
            bool exists = entryIndex >= 0 && entryIndex < tube.EntryCount;
            switch (m_State.Tool)
            {
                case BrushTool.Paint when exists:
                    m_Commands.PaintEntry(tubeIndex, entryIndex, m_State.BrushColor);
                    return entryIndex;
                case BrushTool.Paint when tube.CanAdd:
                    return m_Commands.AddEntry(tubeIndex, m_State.BrushColor);
                case BrushTool.Erase when exists:
                    m_Commands.RemoveEntry(tubeIndex, entryIndex);
                    return k_NoEntry;
                case BrushTool.Select when exists:
                    return entryIndex;
                default:
                    return k_NoEntry;
            }
        }
    }
}
