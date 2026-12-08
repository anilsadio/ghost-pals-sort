namespace GhostPalsSort.Logic.Validation
{
    public enum ValidationIssueKind
    {
        InvalidPalColor = 0,
        ColorTotalMismatch = 1,
        NotEnoughTargets = 2,
        TargetCapacityMismatch = 3,
        TargetCapacityOutOfRange = 4,
        ReserveCapacityOutOfRange = 5,
        GiverSlotsOutOfRange = 6,
        GiverCapacityMismatch = 7,
        DuplicateBoundColor = 8,
        BoundColorUnused = 9,
        CoverColorMissing = 10,
        ContentsExceedCapacity = 11,
        ExtraTubeSpotMissing = 12,
        ExtraTubeCapacityOutOfRange = 13,
        ColorTotalTooLarge = 14,
        LockTrap = 15
    }
}
