using System;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.App.Flow
{
    /// <summary>A level played outside the roster (editor "play this level"): all boosters, no saved progress.</summary>
    public sealed class PinnedLevel : ICurrentLevel
    {
        public PinnedLevel(LevelData data)
        {
            Data = data ?? throw new ArgumentNullException(nameof(data));
        }

        public LevelData Data { get; }

        public int Index => LevelStartRequest.NotInRoster;

        public int Slot => LevelStartRequest.NotInRoster;

        public bool BoostersUnlocked => true;

        public bool SavesProgress => false;

        public LevelStartRequest NextRequest(LevelProgressService progress)
        {
            return LevelStartRequest.Roster(0);
        }
    }
}
