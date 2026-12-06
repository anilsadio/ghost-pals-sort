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

        // Presentation only: the level's tube size as a fraction of the shared board scale cap. Rules never read it.
        public float TubeScale { get; init; } = 1f;
    }
}
