using System.Collections.Generic;

namespace GhostPalsSort.Logic.Model
{
    public sealed record LevelData(
        string Id,
        int TargetCapacity,
        IReadOnlyList<TubeData> Tubes,
        float ExtraTubeSpotX,
        float ExtraTubeSpotY)
    {
        public IReadOnlyList<ShelfData> Shelves { get; init; } = System.Array.Empty<ShelfData>();
    }
}
