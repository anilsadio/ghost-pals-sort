using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Flow
{
    /// <summary>The ordered levels the game plays, as pure data.</summary>
    public interface ILevelCatalog
    {
        int Count { get; }

        LevelData Get(int index);

        /// <summary>False for early levels that hide Undo and Extra tube.</summary>
        bool AreBoostersUnlocked(int index);
    }
}
