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

        public BoardSpawnerSetup(PalView palPrefab, TubeView tubePrefab, ShelfView shelfPrefab, Transform boardRoot,
            Transform shelvesRoot, Transform palPoolRoot, Transform tubePoolRoot)
        {
            PalPrefab = palPrefab;
            TubePrefab = tubePrefab;
            ShelfPrefab = shelfPrefab;
            BoardRoot = boardRoot;
            ShelvesRoot = shelvesRoot;
            PalPoolRoot = palPoolRoot;
            TubePoolRoot = tubePoolRoot;
        }
    }
}
