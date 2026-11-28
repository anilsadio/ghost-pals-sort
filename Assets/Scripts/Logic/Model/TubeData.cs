using System.Collections.Generic;

namespace GhostPalsSort.Logic.Model
{
    public sealed record TubeData(
        TubeKind Kind,
        int Capacity,
        float X,
        float Y,
        PalColor BoundColor,
        PalColor CoverColor,
        IReadOnlyList<PalData> Contents,
        int GiverVisibleSlots,
        IReadOnlyList<PalData> GiverQueue);
}
