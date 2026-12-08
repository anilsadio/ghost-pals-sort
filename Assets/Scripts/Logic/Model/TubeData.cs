using System;
using System.Collections.Generic;

namespace GhostPalsSort.Logic.Model
{
    // One authored tube. Contents and the giver queue default to empty, so readers never null-check them.
    public sealed record TubeData(TubeKind Kind, int Capacity, float X, float Y)
    {
        public PalColor BoundColor { get; init; } = PalColor.None;
        public PalColor CoverColor { get; init; } = PalColor.None;
        public IReadOnlyList<PalData> Contents { get; init; } = Array.Empty<PalData>();
        public int GiverVisibleSlots { get; init; }
        public IReadOnlyList<PalData> GiverQueue { get; init; } = Array.Empty<PalData>();
    }
}
