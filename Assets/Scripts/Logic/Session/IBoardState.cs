using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Session
{
    /// <summary>
    /// What the player may see of each tube right now. Hidden information stays in the logic:
    /// a hidden Pal, or any Pal in a covered tube, reads as <see cref="PalColor.Hidden"/>.
    /// </summary>
    public interface IBoardState
    {
        int GetCount(int tubeId);

        /// <summary>Pal at <paramref name="slot"/> (0 = bottom), masked as described on the interface.</summary>
        Pal GetPal(int tubeId, int slot);

        bool IsLocked(int tubeId);
        bool IsCovered(int tubeId);
        bool IsClosed(int tubeId);
        PalColor GetBoundColor(int tubeId);
        PalColor GetCoverColor(int tubeId);

        /// <summary>Pals still waiting in a giver's queue; 0 for other tubes.</summary>
        int GetGiverRemaining(int tubeId);
    }
}
