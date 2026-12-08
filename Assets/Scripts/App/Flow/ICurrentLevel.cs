using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.App.Flow
{
    /// <summary>The level in play. A roster level and a pinned level differ in persistence and in what comes next.</summary>
    public interface ICurrentLevel
    {
        LevelData Data { get; }

        /// <summary>Raw level index (keeps counting past the roster), or -1 for a pinned level.</summary>
        int Index { get; }

        /// <summary>Roster slot the level plays, or -1 for a pinned level.</summary>
        int Slot { get; }

        bool BoostersUnlocked { get; }

        /// <summary>True when winning this level moves the saved progress forward.</summary>
        bool SavesProgress { get; }

        /// <summary>Where Next goes from this level. Pure: progress only moves when the request is started.</summary>
        LevelStartRequest NextRequest(LevelProgressService progress);
    }
}
