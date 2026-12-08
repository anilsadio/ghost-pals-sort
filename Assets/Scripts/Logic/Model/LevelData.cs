using System.Collections.Generic;

namespace GhostPalsSort.Logic.Model
{
    public sealed record LevelData(
        string Id,
        int ExtraTubeCapacity,
        IReadOnlyList<TubeData> Tubes,
        float ExtraTubeSpotX,
        float ExtraTubeSpotY)
    {
        public LevelDifficulty Difficulty { get; init; } = LevelDifficulty.Normal;
        public IReadOnlyList<ShelfData> Shelves { get; init; } = System.Array.Empty<ShelfData>();
    }
}
