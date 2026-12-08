using System;

namespace GhostPalsSort.Logic.Flow
{
    public sealed class LevelLoop
    {
        private readonly int m_RosterCount;
        private readonly int m_LoopStartIndex;

        public LevelLoop(int rosterCount, int loopStartIndex)
        {
            if (rosterCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(rosterCount));
            }

            if (loopStartIndex < 0 || loopStartIndex >= rosterCount)
            {
                throw new ArgumentOutOfRangeException(nameof(loopStartIndex));
            }

            m_RosterCount = rosterCount;
            m_LoopStartIndex = loopStartIndex;
        }

        public int SlotOf(int rawIndex)
        {
            if (rawIndex < m_RosterCount)
            {
                return rawIndex < 0 ? 0 : rawIndex;
            }

            return m_LoopStartIndex + (rawIndex - m_RosterCount) % (m_RosterCount - m_LoopStartIndex);
        }
    }
}
