using GhostPalsSort.Presentation.Fx;
using GhostPalsSort.Presentation.Pal;
using GhostPalsSort.Presentation.Tube;
using UnityEngine;

namespace GhostPalsSort.Presentation.Board
{
    // The scene wiring a BoardSpawner builds from: prefabs, the board root and the pool parents.
    public readonly struct BoardSpawnerSetup
    {
        public readonly PalView PalPrefab;
        public readonly TubeView TubePrefab;
        public readonly ShelfView ShelfPrefab;
        public readonly Transform BoardRoot;
        public readonly Transform ShelvesRoot;
        public readonly Transform PalPoolRoot;
        public readonly Transform TubePoolRoot;
        public readonly CoverVisual CoverPrefab;
        public readonly GiverVisual GiverPrefab;
        public readonly ColorLabelVisual ColorLabelPrefab;
        public readonly TubeCapVisual CapPrefab;
        public readonly ReserveBadgeVisual ReserveBadgePrefab;
        public readonly PalTrailFx TrailPrefab;
        public readonly Transform TrailPoolRoot;

        public BoardSpawnerSetup(PalView palPrefab, TubeView tubePrefab, ShelfView shelfPrefab, Transform boardRoot,
            Transform shelvesRoot, Transform palPoolRoot, Transform tubePoolRoot, CoverVisual coverPrefab,
            GiverVisual giverPrefab, ColorLabelVisual colorLabelPrefab, TubeCapVisual capPrefab,
            ReserveBadgeVisual reserveBadgePrefab, PalTrailFx trailPrefab, Transform trailPoolRoot)
        {
            PalPrefab = palPrefab;
            TubePrefab = tubePrefab;
            ShelfPrefab = shelfPrefab;
            BoardRoot = boardRoot;
            ShelvesRoot = shelvesRoot;
            PalPoolRoot = palPoolRoot;
            TubePoolRoot = tubePoolRoot;
            CoverPrefab = coverPrefab;
            GiverPrefab = giverPrefab;
            ColorLabelPrefab = colorLabelPrefab;
            CapPrefab = capPrefab;
            ReserveBadgePrefab = reserveBadgePrefab;
            TrailPrefab = trailPrefab;
            TrailPoolRoot = trailPoolRoot;
        }
    }
}
