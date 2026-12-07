using System;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.App.Flow
{
    /// <summary>Where a level run begins: a roster position, or one pinned level that is not part of the roster.</summary>
    public readonly struct LevelStartRequest
    {
        /// <summary>The level index reported for a pinned level, which is not in the roster.</summary>
        public const int NotInRoster = -1;

        private LevelStartRequest(int rosterIndex, LevelData pinnedLevel)
        {
            RosterIndex = rosterIndex;
            PinnedLevel = pinnedLevel;
        }

        public bool IsPinned => PinnedLevel != null;

        /// <summary>Roster position to start at; meaningless when <see cref="IsPinned"/>.</summary>
        public int RosterIndex { get; }

        public LevelData PinnedLevel { get; }

        public static LevelStartRequest Roster(int index)
        {
            return new LevelStartRequest(index, null);
        }

        public static LevelStartRequest Pinned(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            return new LevelStartRequest(NotInRoster, level);
        }
    }
}
