using System;
using GhostPalsSort.Logic.Flow;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.App.Flow
{
    /// <summary>
    /// Roster position plus persistence. A win saves the next index at once but <see cref="Current"/> stays on the
    /// won level, so Restart replays it; only <see cref="Begin"/> (starting the next level) moves on.
    /// </summary>
    public sealed class LevelProgressService
    {
        private readonly LevelLoop m_Loop;
        private readonly LevelProgression m_Progression;
        private readonly ISaveService m_Save;
        private bool m_HasPending;
        private int m_PendingIndex;

        public LevelProgressService(LevelLoop loop, ISaveService save)
        {
            m_Loop = loop ?? throw new ArgumentNullException(nameof(loop));
            m_Save = save ?? throw new ArgumentNullException(nameof(save));
            m_Progression = new LevelProgression(save.LevelIndex);
        }

        /// <summary>The raw level index: keeps counting past the roster.</summary>
        public int Current => m_Progression.Current;

        /// <summary>The roster slot the current level plays.</summary>
        public int CurrentSlot => m_Loop.SlotOf(m_Progression.Current);

        /// <summary>Makes <paramref name="index"/> (raw, clamped at 0) the current level and drops any pending advance.</summary>
        public void Begin(int index)
        {
            m_Progression.Set(index);
            m_HasPending = false;
        }

        /// <summary>Saves the index after the current level and remembers it as <see cref="NextIndex"/>.</summary>
        public void RecordWin()
        {
            m_PendingIndex = m_Progression.Next;
            m_HasPending = true;
            m_Save.LevelIndex = m_PendingIndex;
        }

        /// <summary>The level Next goes to: the recorded one after a win, else the one after the current.</summary>
        public int NextIndex => m_HasPending ? m_PendingIndex : m_Progression.Next;
    }
}
