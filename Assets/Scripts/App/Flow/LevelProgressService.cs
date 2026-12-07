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
        private readonly LevelProgression m_Progression;
        private readonly ISaveService m_Save;
        private bool m_HasPending;
        private int m_PendingIndex;

        public LevelProgressService(ILevelCatalog catalog, ISaveService save)
        {
            if (catalog == null)
            {
                throw new ArgumentNullException(nameof(catalog));
            }

            m_Save = save ?? throw new ArgumentNullException(nameof(save));
            m_Progression = new LevelProgression(catalog.Count, save.LevelIndex);
        }

        public int Current => m_Progression.Current;

        /// <summary>Makes <paramref name="index"/> (clamped) the current level and drops any pending advance.</summary>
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
