using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Session
{
    /// <summary>
    /// Where things are on the board: tubes (kind, capacity, position) and decorative shelves, in board units.
    /// Changes only when a level starts or the extra tube is added.
    /// </summary>
    public interface IBoardLayout
    {
        /// <summary>Number of tubes, extra tube included; 0 before the first level starts.</summary>
        int TubeCount { get; }

        TubeKind GetKind(int tubeId);
        int GetCapacity(int tubeId);
        float GetTubeX(int tubeId);
        float GetTubeY(int tubeId);

        int ShelfCount { get; }
        float GetShelfX(int index);
        float GetShelfY(int index);

        /// <summary>Width factor over the natural shelf width; 1 is natural.</summary>
        float GetShelfWidth(int index);
    }
}
