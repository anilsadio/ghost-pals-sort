using System;
using System.Collections.Generic;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Presentation.Fx;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Pal;
using GhostPalsSort.Presentation.Pooling;
using GhostPalsSort.Presentation.Tube;
using UnityEngine;

namespace GhostPalsSort.Presentation.Board
{
    // Builds the board from pools: tubes, their Pals and shelves, read from the board reader. Owns the pools, the
    // shared Pal material sets, the reveal clones and the dust trails, and the per-level view settings.
    public sealed class BoardSpawner : IDisposable
    {
        public const int k_PalPoolSize = 110;
        private const int k_PalsPerTube = 12;

        private readonly IBoardReader m_Reader;
        private readonly BoardLayoutConfig m_Layout;
        private readonly MotionConfig m_Motion;
        private readonly PalCatalog m_Catalog;
        private readonly Transform m_BoardRoot;
        private readonly Transform m_ShelvesRoot;
        private readonly ComponentPool<PalView> m_PalPool;
        private readonly ComponentPool<TubeView> m_TubePool;
        private readonly ComponentPool<ShelfView> m_ShelfPool;
        private readonly TubePartPools m_PartPools;
        private readonly PalMaterialSets m_MaterialSets;
        private readonly List<TubeView> m_Tubes = new(BoardLayout.k_MaxTubes);
        private readonly List<ShelfView> m_Shelves = new(BoardLayout.k_MaxShelfSlots);
        private readonly Vector2[] m_ShelfPositions = new Vector2[BoardLayout.k_MaxShelves];
        private readonly float[] m_ShelfWidths = new float[BoardLayout.k_MaxShelves];
        private TubeViewSettings m_TubeSettings;
        private PalViewSettings m_PalSettings;

        public BoardSpawner(BoardSpawnerSetup setup, IBoardReader reader, BoardLayoutConfig layout, MotionConfig motion,
            PalCatalog catalog)
        {
            m_Reader = reader;
            m_Layout = layout;
            m_Motion = motion;
            m_Catalog = catalog;
            m_BoardRoot = setup.BoardRoot;
            m_ShelvesRoot = setup.ShelvesRoot;
            m_PalPool = new ComponentPool<PalView>(setup.PalPrefab, setup.PalPoolRoot, k_PalPoolSize);
            m_PalPool.Prewarm();
            m_TubePool = new ComponentPool<TubeView>(setup.TubePrefab, setup.TubePoolRoot, BoardLayout.k_MaxTubes);
            m_TubePool.Prewarm();
            m_ShelfPool = new ComponentPool<ShelfView>(setup.ShelfPrefab, setup.ShelvesRoot, BoardLayout.k_MaxShelfSlots);
            m_ShelfPool.Prewarm();
            m_PartPools = new TubePartPools(setup.CoverPrefab, setup.GiverPrefab, setup.ColorLabelPrefab, setup.CapPrefab,
    setup.TubePoolRoot);
            m_MaterialSets = new PalMaterialSets(catalog);
            Trails = new PalTrailPool(setup.TrailPrefab, setup.TrailPoolRoot != null ? setup.TrailPoolRoot : setup.PalPoolRoot,
                motion.TrailLinger);
        }

        public IReadOnlyList<TubeView> Tubes => m_Tubes;
        public BoardMirror Mirror { get; } = new(BoardLayout.k_MaxTubes, k_PalsPerTube);
        public RevealMaterialPool RevealPool { get; } = new();
        public PalTrailPool Trails { get; }

        // Releases the previous level and spawns the shelves; tubes follow through SpawnTube.
        public void BeginLevel()
        {
            ReleaseAll();
            m_TubeSettings = new TubeViewSettings(m_Layout, m_Motion);
            m_PalSettings = new PalViewSettings(m_Motion, m_Layout, m_MaterialSets);
            RevealPool.Warm(m_Catalog.HiddenMaterial, m_Layout.RevealPoolSize);
            SpawnShelves();
        }

        // Tube ids are dense: the next tube spawned must be the next id (level tubes, then the extra tube).
        public TubeView SpawnTube(int tubeId)
        {
            if (tubeId != m_Tubes.Count || tubeId >= BoardLayout.k_MaxTubes)
            {
                throw new InvalidOperationException($"Tube id {tubeId} is out of sequence (views: {m_Tubes.Count})");
            }

            TubeView tube = m_TubePool.Rent();
            tube.transform.SetParent(m_BoardRoot, false);
            tube.Setup(tubeId, m_Reader.GetKind(tubeId), m_Reader.GetCapacity(tubeId),
                new Vector2(m_Reader.GetTubeX(tubeId), m_Reader.GetTubeY(tubeId)), m_TubeSettings, m_PartPools);
            ConfigureState(tubeId, tube);
            m_Tubes.Add(tube);
            if (m_Reader.GetKind(tubeId) == TubeKind.Reserve)
            {
                SpawnExtraTubeShelf(tubeId);
            }

            int count = m_Reader.GetCount(tubeId);
            for (int slot = 0; slot < count; slot++)
            {
                SpawnPal(tubeId, tube, slot, tube.GetSlotLocalPosition(slot));
            }

            return tube;
        }

        // A Pal a giver just supplied into the slot, placed where it steps out from.
        public PalView SpawnSuppliedPal(int tubeId, int slot)
        {
            TubeView tube = m_Tubes[tubeId];
            return SpawnPal(tubeId, tube, slot, tube.GetSpawnLocalPosition(slot));
        }

        public void Dispose()
        {
            RevealPool.Dispose();
            Trails.Dispose();
            m_PalPool.Dispose();
            m_TubePool.Dispose();
            m_PartPools.Dispose();
            m_ShelfPool.Dispose();
        }

        private void ConfigureState(int tubeId, TubeView tube)
        {
            tube.SetLocked(m_Reader.IsLocked(tubeId));
            tube.ConfigureObstacles(m_Reader.GetBoundColor(tubeId), m_Reader.GetCoverColor(tubeId), m_Reader.IsCovered(tubeId), m_Catalog);
            tube.SetGiverRemaining(m_Reader.GetGiverRemaining(tubeId));
            if (m_Reader.IsClosed(tubeId))
            {
                tube.CloseGiver();
            }
        }

        private PalView SpawnPal(int tubeId, TubeView tube, int slot, Vector3 localPosition)
        {
            Logic.Model.Pal data = m_Reader.GetPal(tubeId, slot);
            bool locked = m_Reader.IsLocked(tubeId);
            PalView pal = m_PalPool.Rent();
            Transform palTransform = pal.transform;
            palTransform.SetParent(tube.PalAnchor, false);
            palTransform.localPosition = localPosition;
            palTransform.localRotation = Quaternion.identity;
            pal.Configure(m_PalSettings);
            pal.PalId = data.PalId;
            pal.Apply(data.Color, data.IsHidden || data.Color == PalColor.Hidden);
            pal.SetDimmed(locked);
            pal.PlayState(locked ? PalVisualState.SleepIdle : PalVisualState.Idle);
            Mirror.Add(tubeId, pal);
            return pal;
        }

        private void SpawnShelves()
        {
            LayoutMetrics metrics = m_TubeSettings.Metrics;
            int shelfCount = Mathf.Min(m_Reader.ShelfCount, BoardLayout.k_MaxShelves);
            for (int shelfIndex = 0; shelfIndex < shelfCount; shelfIndex++)
            {
                ShelfView shelf = m_ShelfPool.Rent();
                shelf.transform.SetParent(m_ShelvesRoot, false);
                shelf.Place(
                    new Vector2(m_Reader.GetShelfX(shelfIndex), m_Reader.GetShelfY(shelfIndex)),
                    metrics,
                    m_Layout.ShelfWidthRatio,
                    m_Reader.GetShelfWidth(shelfIndex),
                    m_Layout.ShelfZ);
                m_Shelves.Add(shelf);
            }
        }

        private void SpawnExtraTubeShelf(int tubeId)
        {
            int levelShelves = Mathf.Min(m_Reader.ShelfCount, BoardLayout.k_MaxShelves);
            for (int shelfIndex = 0; shelfIndex < levelShelves; shelfIndex++)
            {
                m_ShelfPositions[shelfIndex] = new Vector2(m_Reader.GetShelfX(shelfIndex), m_Reader.GetShelfY(shelfIndex));
                m_ShelfWidths[shelfIndex] = m_Reader.GetShelfWidth(shelfIndex);
            }

            LayoutMetrics metrics = m_TubeSettings.Metrics;
            var tubeBase = new Vector2(m_Reader.GetTubeX(tubeId), m_Reader.GetTubeY(tubeId));
            if (!ExtraTubeShelf.TryPlan(new ReadOnlySpan<Vector2>(m_ShelfPositions, 0, levelShelves),
                    new ReadOnlySpan<float>(m_ShelfWidths, 0, levelShelves), tubeBase, metrics, m_Layout.ShelfWidthRatio,
                    out Vector2 shelfPosition))
            {
                return;
            }

            ShelfView shelf = m_ShelfPool.Rent();
            shelf.transform.SetParent(m_ShelvesRoot, false);
            shelf.Place(shelfPosition, metrics, m_Layout.ShelfWidthRatio, 1f, m_Layout.ShelfZ);
            m_Shelves.Add(shelf);
        }

        private void ReleaseAll()
        {
            Trails.ReleaseAll();
            for (int tubeId = 0; tubeId < Mirror.TubeSlots; tubeId++)
            {
                List<PalView> pals = Mirror.GetPals(tubeId);
                for (int slot = 0; slot < pals.Count; slot++)
                {
                    m_PalPool.Return(pals[slot]);
                }
            }

            Mirror.Clear();
            for (int tubeIndex = 0; tubeIndex < m_Tubes.Count; tubeIndex++)
            {
                m_TubePool.Return(m_Tubes[tubeIndex]);
            }

            m_Tubes.Clear();
            for (int shelfIndex = 0; shelfIndex < m_Shelves.Count; shelfIndex++)
            {
                m_ShelfPool.Return(m_Shelves[shelfIndex]);
            }

            m_Shelves.Clear();
        }
    }
}
