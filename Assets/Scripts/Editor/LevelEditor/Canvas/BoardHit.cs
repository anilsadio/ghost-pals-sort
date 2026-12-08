using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Editor.LevelEditor
{
    // What lies under a canvas point. Slot is the Pal slot inside a hit tube, or -1 on the rim or base.
    public readonly struct BoardHit
    {
        public static readonly BoardHit None = new BoardHit(BoardHitKind.None, TubeIds.k_NoTube, -1, -1);

        public readonly BoardHitKind Kind;
        public readonly int TubeIndex;
        public readonly int Slot;
        public readonly int ShelfIndex;

        private BoardHit(BoardHitKind kind, int tubeIndex, int slot, int shelfIndex)
        {
            Kind = kind;
            TubeIndex = tubeIndex;
            Slot = slot;
            ShelfIndex = shelfIndex;
        }

        public static BoardHit OnTube(int tubeIndex, int slot)
        {
            return new BoardHit(BoardHitKind.Tube, tubeIndex, slot, -1);
        }

        public static BoardHit OnExtraSpot()
        {
            return new BoardHit(BoardHitKind.ExtraSpot, TubeIds.k_NoTube, -1, -1);
        }

        public static BoardHit OnShelf(int shelfIndex)
        {
            return new BoardHit(BoardHitKind.Shelf, TubeIds.k_NoTube, -1, shelfIndex);
        }
    }
}
