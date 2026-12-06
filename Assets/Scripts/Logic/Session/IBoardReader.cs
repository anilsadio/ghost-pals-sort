using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Session
{
    public interface IBoardReader
    {
        int TubeCount { get; }
        int TargetCapacity { get; }

        TubeKind GetKind(int tubeId);
        int GetCapacity(int tubeId);
        int GetCount(int tubeId);
        Pal GetPal(int tubeId, int slot);
        bool IsLocked(int tubeId);
        bool IsCovered(int tubeId);
        bool IsClosed(int tubeId);
        PalColor GetBoundColor(int tubeId);
        PalColor GetCoverColor(int tubeId);
        int GetGiverRemaining(int tubeId);
        int GetVisibleSlots(int tubeId);
        float GetTubeX(int tubeId);
        float GetTubeY(int tubeId);
        int ShelfCount { get; }
        float GetShelfX(int index);
        float GetShelfY(int index);
        float GetShelfWidthScale(int index);

        // The level's tube size as a fraction of the shared board scale cap (1 = the usual size).
        float TubeScale { get; }
    }
}
