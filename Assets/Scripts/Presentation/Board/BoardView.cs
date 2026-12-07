using System;
using System.Collections.Generic;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Presentation.Fx;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Pal;
using GhostPalsSort.Presentation.Pooling;
using GhostPalsSort.Presentation.Tube;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace GhostPalsSort.Presentation.Board
{
    public sealed class BoardView : MonoBehaviour, IPalMotionListener
    {
        private const int k_PalPoolSize = 110;
        private const int k_TubePoolSize = 20;
        private const int k_PalsPerTube = 12;
        private const float k_HoverHeadroomSlots = 1.5f;
        private const float k_LandFeedbackInterval = 0.05f;

        [SerializeField] private PalView m_PalPrefab;
        [SerializeField] private TubeView m_TubePrefab;
        [SerializeField] private Transform m_BoardRoot;
        [SerializeField] private Transform m_PalPoolRoot;
        [SerializeField] private Transform m_TubePoolRoot;
        [SerializeField] private SelectionFxView m_SelectionFx;
        [SerializeField] private ShelfView m_ShelfPrefab;
        [SerializeField] private Transform m_ShelvesRoot;

        private readonly List<TubeView> m_Tubes = new(k_TubePoolSize);
        private readonly List<ShelfView> m_Shelves = new(BoardLayout.k_MaxShelves);
        private readonly List<IDisposable> m_Subscriptions = new(8);
        private readonly BoardMirror m_Mirror = new(k_TubePoolSize, k_PalsPerTube);
        private readonly int[] m_PendingDepartures = new int[k_TubePoolSize];
        private readonly int[] m_PendingArrivals = new int[k_TubePoolSize];
        private readonly bool[] m_LockPending = new bool[k_TubePoolSize];
        private readonly List<PendingReveal> m_PendingReveals = new(k_PalPoolSize);
        private readonly float[] m_LastLandFeedback = new float[k_TubePoolSize];
        private readonly List<int> m_PendingCovers = new(k_TubePoolSize);

        private IBoardReader m_Reader;
        private GameFeelConfig m_Feel;
        private BoardLayoutConfig m_Layout;
        private PalCatalog m_Catalog;
        private BoardFitter m_Fitter;
        private IAudioService m_Audio;
        private IHapticsService m_Haptics;
        private IPublisher<WinPresentationDoneMessage> m_WinDonePublisher;
        private PalMotionDirector m_Director;
        private ComponentPool<PalView> m_PalPool;
        private ComponentPool<TubeView> m_TubePool;
        private ComponentPool<ShelfView> m_ShelfPool;
        private PalMaterialSets m_MaterialSets;
        private RevealMaterialPool m_RevealPool;
        private int m_LastFastForwardFrame = -1;
        private int m_RunningCompletions;
        private int m_LockPendingCount;
        private bool m_Won;
        private bool m_WinPublished;
        private bool m_AssertPending;

        private readonly struct PendingReveal
        {
            public readonly int TubeId;
            public readonly PalView Pal;
            public readonly PalColor Color;

            public PendingReveal(int tubeId, PalView pal, PalColor color)
            {
                TubeId = tubeId;
                Pal = pal;
                Color = color;
            }
        }

        public IReadOnlyList<TubeView> Tubes => m_Tubes;

        [Inject]
        public void Construct(
            IBoardReader reader,
            GameFeelConfig feel,
            BoardLayoutConfig layout,
            PalCatalog catalog,
            BoardFitter fitter,
            IAudioService audio,
            IHapticsService haptics,
            ISubscriber<LevelStartedMessage> levelStarted,
            ISubscriber<GroupLiftedMessage> groupLifted,
            ISubscriber<GroupDroppedMessage> groupDropped,
            ISubscriber<PalsMovedMessage> palsMoved,
            ISubscriber<PalRevealedMessage> palRevealed,
            ISubscriber<TubeLockedMessage> tubeLocked,
            ISubscriber<LevelWonMessage> levelWon,
            ISubscriber<ExtraTubeAddedMessage> extraTubeAdded,
            ISubscriber<CoverOpenedMessage> coverOpened,
            ISubscriber<GiverRefilledMessage> giverRefilled,
            ISubscriber<GiverClosedMessage> giverClosed,
            IPublisher<WinPresentationDoneMessage> winDonePublisher)
        {
            m_Reader = reader;
            m_Feel = feel;
            m_Layout = layout;
            m_Catalog = catalog;
            m_MaterialSets = new PalMaterialSets(catalog);
            m_Fitter = fitter;
            m_Audio = audio;
            m_Haptics = haptics;
            m_WinDonePublisher = winDonePublisher;
            m_Director = new PalMotionDirector(feel, catalog, this, k_PalPoolSize);
            m_RevealPool = new RevealMaterialPool();
            m_Director.RevealPool = m_RevealPool;

            m_Subscriptions.Add(levelStarted.Subscribe(OnLevelStarted));
            m_Subscriptions.Add(groupLifted.Subscribe(OnGroupLifted));
            m_Subscriptions.Add(groupDropped.Subscribe(OnGroupDropped));
            m_Subscriptions.Add(palsMoved.Subscribe(OnPalsMoved));
            m_Subscriptions.Add(palRevealed.Subscribe(OnPalRevealed));
            m_Subscriptions.Add(tubeLocked.Subscribe(OnTubeLocked));
            m_Subscriptions.Add(levelWon.Subscribe(OnLevelWon));
            m_Subscriptions.Add(extraTubeAdded.Subscribe(OnExtraTubeAdded));
            m_Subscriptions.Add(coverOpened.Subscribe(OnCoverOpened));
            m_Subscriptions.Add(giverRefilled.Subscribe(OnGiverRefilled));
            m_Subscriptions.Add(giverClosed.Subscribe(OnGiverClosed));
        }

        private void Awake()
        {
            Transform palRoot = m_PalPoolRoot != null ? m_PalPoolRoot : transform;
            Transform tubeRoot = m_TubePoolRoot != null ? m_TubePoolRoot : transform;
            m_PalPool = new ComponentPool<PalView>(m_PalPrefab, palRoot, k_PalPoolSize, k_PalPoolSize);
            m_TubePool = new ComponentPool<TubeView>(m_TubePrefab, tubeRoot, k_TubePoolSize, k_TubePoolSize);
            if (m_ShelfPrefab != null)
            {
                Transform shelfRoot = m_ShelvesRoot != null ? m_ShelvesRoot : transform;
                m_ShelfPool = new ComponentPool<ShelfView>(m_ShelfPrefab, shelfRoot, BoardLayout.k_MaxShelves, BoardLayout.k_MaxShelves);
            }
        }

        private void LateUpdate()
        {
            if (!m_AssertPending)
            {
                return;
            }

            m_AssertPending = false;
            m_Mirror.AssertMatches(m_Reader);
        }

        private void OnDestroy()
        {
            for (int subscriptionIndex = 0; subscriptionIndex < m_Subscriptions.Count; subscriptionIndex++)
            {
                m_Subscriptions[subscriptionIndex].Dispose();
            }

            m_Subscriptions.Clear();
            if (m_Director != null)
            {
                m_Director.KillAll();
            }

            m_RevealPool?.Dispose();
            m_PalPool?.Dispose();
            m_TubePool?.Dispose();
            m_ShelfPool?.Dispose();
        }

        public void OnPalLanded(int tubeId)
        {
            if (tubeId < 0 || tubeId >= k_TubePoolSize)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now - m_LastLandFeedback[tubeId] < k_LandFeedbackInterval)
            {
                return;
            }

            m_LastLandFeedback[tubeId] = now;
            m_Audio.Play(SfxId.Land);
            m_Haptics.Impact(HapticLevel.Light);
        }

        public void OnPalSettled(int sourceTube, int targetTube)
        {
            if (sourceTube == targetTube)
            {
                return;
            }

            m_PendingDepartures[sourceTube] = Mathf.Max(0, m_PendingDepartures[sourceTube] - 1);
            m_PendingArrivals[targetTube] = Mathf.Max(0, m_PendingArrivals[targetTube] - 1);

            ApplyPendingReveals(sourceTube);
            ApplyPendingReveals(targetTube);
            RefreshGlow(sourceTube);
            RefreshGlow(targetTube);

            if (m_PendingArrivals[targetTube] == 0 && m_LockPending[targetTube])
            {
                m_LockPending[targetTube] = false;
                m_LockPendingCount--;
                StartCompletion(targetTube);
            }
        }

        public void OnTubeCompleted(int tubeId)
        {
            m_RunningCompletions = Mathf.Max(0, m_RunningCompletions - 1);
            TryProcessCovers();
            TryPublishWinDone();
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            m_Director.KillAll();
            HideSelectionFx();
            ResetTracking();
            ReleaseAll();
            m_RevealPool.Warm(m_Catalog.HiddenMaterial, m_Feel.RevealPoolSize);
            SpawnShelves();
            for (int tubeId = 0; tubeId < m_Reader.TubeCount; tubeId++)
            {
                SpawnTube(tubeId);
            }

            m_Fitter.FitNow();
            m_AssertPending = true;
        }

        private void OnGroupLifted(GroupLiftedMessage message)
        {
            FastForward();
            m_Director.Lift(m_Mirror.GetPals(message.TubeId), m_Tubes[message.TubeId], message.Count);
            if (m_SelectionFx != null)
            {
                m_SelectionFx.ShowAt(m_Tubes[message.TubeId], m_Mirror.GetPals(message.TubeId).Count - 1, message.Count, m_Feel.SelectLift);
            }
        }

        private void OnGroupDropped(GroupDroppedMessage message)
        {
            FastForward();
            HideSelectionFx();
            m_Director.Return(m_Mirror.GetPals(message.TubeId), m_Tubes[message.TubeId], message.Count);
        }

        private void OnPalsMoved(PalsMovedMessage message)
        {
            FastForward();
            HideSelectionFx();
            m_Mirror.MoveTop(message.FromTube, message.ToTube, message.MovedCount);
            // The top Pal of the group leaves first and settles in the lowest free slot (v1.2).
            m_Mirror.ReverseTopKeepingIds(message.ToTube, message.MovedCount);

            List<PalView> targetPals = m_Mirror.GetPals(message.ToTube);
            TubeView sourceTube = m_Tubes[message.FromTube];
            TubeView targetTube = m_Tubes[message.ToTube];
            int baseSlot = targetPals.Count - message.MovedCount;
            for (int orderIndex = 0; orderIndex < message.MovedCount; orderIndex++)
            {
                int slot = baseSlot + orderIndex;
                m_PendingDepartures[message.FromTube]++;
                m_PendingArrivals[message.ToTube]++;
                m_Director.Travel(targetPals[slot], sourceTube, targetTube, slot, orderIndex);
            }

            if (message.ReturnedCount > 0)
            {
                m_Director.Return(m_Mirror.GetPals(message.FromTube), m_Tubes[message.FromTube], message.ReturnedCount);
            }

            RefreshGlow(message.FromTube);
            RefreshGlow(message.ToTube);
            RefreshGiverCounter(message.FromTube);
            RefreshGiverCounter(message.ToTube);
            m_AssertPending = true;
        }

        private void OnCoverOpened(CoverOpenedMessage message)
        {
            FastForward();
            ApplyTrueColors(message.TubeId);
            m_PendingCovers.Add(message.TubeId);
            TryProcessCovers();
        }

        private void OnGiverRefilled(GiverRefilledMessage message)
        {
            FastForward();
            TubeView tube = m_Tubes[message.TubeId];
            List<PalView> pals = m_Mirror.GetPals(message.TubeId);
            for (int stepIndex = 0; stepIndex < message.Count; stepIndex++)
            {
                int slot = pals.Count;
                PalView pal = SpawnPal(message.TubeId, tube, slot, -1, true);
                m_Director.StepOut(pal, tube, slot, stepIndex);
            }

            tube.SetGiverRemaining(message.Remaining);
            m_AssertPending = true;
        }

        private void OnGiverClosed(GiverClosedMessage message)
        {
            FastForward();
            m_Tubes[message.TubeId].CloseGiver();
        }

        private void OnPalRevealed(PalRevealedMessage message)
        {
            FastForward();
            PalView pal = m_Mirror.FindPal(message.TubeId, message.PalId);
            if (pal == null)
            {
                return;
            }

            if (IsRevealBlocked(message.TubeId))
            {
                m_PendingReveals.Add(new PendingReveal(message.TubeId, pal, message.Color));
                return;
            }

            m_Director.Reveal(pal, message.Color);
        }

        private void OnTubeLocked(TubeLockedMessage message)
        {
            FastForward();
            if (m_PendingArrivals[message.TubeId] == 0)
            {
                StartCompletion(message.TubeId);
                return;
            }

            m_LockPending[message.TubeId] = true;
            m_LockPendingCount++;
        }

        private void OnLevelWon(LevelWonMessage message)
        {
            FastForward();
            m_Won = true;
            TryPublishWinDone();
        }

        private void OnExtraTubeAdded(ExtraTubeAddedMessage message)
        {
            FastForward();
            SpawnTube(message.TubeId);
            m_Fitter.Refit();
        }

        private void HideSelectionFx()
        {
            if (m_SelectionFx != null)
            {
                m_SelectionFx.Hide();
            }
        }

        private void FastForward()
        {
            if (m_LastFastForwardFrame == Time.frameCount)
            {
                return;
            }

            m_LastFastForwardFrame = Time.frameCount;
            m_Director.FastForwardAll();
        }

        private void ApplyPendingReveals(int tubeId)
        {
            if (IsRevealBlocked(tubeId))
            {
                return;
            }

            for (int revealIndex = m_PendingReveals.Count - 1; revealIndex >= 0; revealIndex--)
            {
                PendingReveal reveal = m_PendingReveals[revealIndex];
                if (reveal.TubeId != tubeId)
                {
                    continue;
                }

                m_PendingReveals.RemoveAt(revealIndex);
                m_Director.Reveal(reveal.Pal, reveal.Color);
            }
        }

        private bool IsRevealBlocked(int tubeId)
        {
            return m_PendingDepartures[tubeId] > 0 || m_PendingArrivals[tubeId] > 0 || m_PendingCovers.Contains(tubeId);
        }

        private void TryProcessCovers()
        {
            if (m_RunningCompletions > 0 || m_LockPendingCount > 0)
            {
                return;
            }

            while (m_PendingCovers.Count > 0)
            {
                int tubeId = m_PendingCovers[0];
                m_PendingCovers.RemoveAt(0);
                OpenCover(tubeId);
            }
        }

        private void OpenCover(int tubeId)
        {
            m_Tubes[tubeId].OpenCover();
            ApplyTrueColors(tubeId);
            ApplyPendingReveals(tubeId);
            RefreshGlow(tubeId);
        }

        private void ApplyTrueColors(int tubeId)
        {
            List<PalView> pals = m_Mirror.GetPals(tubeId);
            int count = Mathf.Min(pals.Count, m_Reader.GetCount(tubeId));
            for (int slot = 0; slot < count; slot++)
            {
                var data = m_Reader.GetPal(tubeId, slot);
                pals[slot].Apply(data.Color, data.IsHidden || data.Color == PalColor.Hidden, m_Catalog);
            }
        }

        private void RefreshGlow(int tubeId)
        {
            PalColor bound = m_Reader.GetBoundColor(tubeId);
            if (bound == PalColor.None)
            {
                return;
            }

            List<PalView> pals = m_Mirror.GetPals(tubeId);
            bool hasColor = false;
            for (int slot = 0; slot < pals.Count && !hasColor; slot++)
            {
                hasColor = !pals[slot].IsHidden && pals[slot].Color == bound;
            }

            m_Tubes[tubeId].SetColorGlow(hasColor);
        }

        private void RefreshGiverCounter(int tubeId)
        {
            if (m_Reader.GetKind(tubeId) != TubeKind.Giver || m_Reader.IsClosed(tubeId))
            {
                return;
            }

            m_Tubes[tubeId].SetGiverRemaining(m_Reader.GetGiverRemaining(tubeId));
        }

        private void StartCompletion(int tubeId)
        {
            m_RunningCompletions++;
            m_Tubes[tubeId].PlayCap(m_Feel.CompletionStagger * m_Reader.GetCount(tubeId));
            m_Director.Complete(m_Mirror.GetPals(tubeId), tubeId);
        }

        private void TryPublishWinDone()
        {
            if (!m_Won || m_WinPublished || m_RunningCompletions > 0 || m_LockPendingCount > 0)
            {
                return;
            }

            m_WinPublished = true;
            m_WinDonePublisher.Publish(new WinPresentationDoneMessage());
        }

        private void ResetTracking()
        {
            Array.Clear(m_PendingDepartures, 0, m_PendingDepartures.Length);
            Array.Clear(m_PendingArrivals, 0, m_PendingArrivals.Length);
            Array.Clear(m_LockPending, 0, m_LockPending.Length);
            m_PendingReveals.Clear();
            m_PendingCovers.Clear();
            Array.Clear(m_LastLandFeedback, 0, m_LastLandFeedback.Length);
            m_RunningCompletions = 0;
            m_LockPendingCount = 0;
            m_Won = false;
            m_WinPublished = false;
        }

        private void ReleaseAll()
        {
            for (int tubeId = 0; tubeId < m_Mirror.TubeSlots; tubeId++)
            {
                List<PalView> pals = m_Mirror.GetPals(tubeId);
                for (int slot = 0; slot < pals.Count; slot++)
                {
                    m_PalPool.Release(pals[slot]);
                }
            }

            m_Mirror.Clear();
            for (int tubeIndex = 0; tubeIndex < m_Tubes.Count; tubeIndex++)
            {
                m_TubePool.Release(m_Tubes[tubeIndex]);
            }

            m_Tubes.Clear();
            ReleaseShelves();
        }

        private void ReleaseShelves()
        {
            if (m_ShelfPool != null)
            {
                for (int shelfIndex = 0; shelfIndex < m_Shelves.Count; shelfIndex++)
                {
                    m_ShelfPool.Release(m_Shelves[shelfIndex]);
                }
            }

            m_Shelves.Clear();
        }

        private void SpawnShelves()
        {
            if (m_ShelfPool == null)
            {
                return;
            }

            LayoutMetrics metrics = BuildMetrics();
            Transform parent = m_ShelvesRoot != null ? m_ShelvesRoot : m_BoardRoot;
            int shelfCount = Mathf.Min(m_Reader.ShelfCount, BoardLayout.k_MaxShelves);
            for (int shelfIndex = 0; shelfIndex < shelfCount; shelfIndex++)
            {
                ShelfView shelf = m_ShelfPool.Get();
                shelf.transform.SetParent(parent, false);
                shelf.Place(
                    new Vector2(m_Reader.GetShelfX(shelfIndex), m_Reader.GetShelfY(shelfIndex)),
                    metrics,
                    m_Layout.ShelfWidthRatio,
                    m_Layout.ShelfZ);
                m_Shelves.Add(shelf);
            }
        }

        private void SpawnTube(int tubeId)
        {
            if (tubeId != m_Tubes.Count || tubeId >= k_TubePoolSize)
            {
                throw new InvalidOperationException($"Tube id {tubeId} is out of sequence (views: {m_Tubes.Count})");
            }

            TubeView tube = m_TubePool.Get();
            tube.transform.SetParent(m_BoardRoot, false);
            tube.Setup(
                tubeId,
                m_Reader.GetKind(tubeId),
                m_Reader.GetCapacity(tubeId),
                new Vector2(m_Reader.GetTubeX(tubeId), m_Reader.GetTubeY(tubeId)),
                BuildMetrics(),
                m_Layout.TubeFrontZ,
                m_Layout);
            tube.SetLiftHeight(m_Feel.LiftHeight);
            tube.SetLocked(m_Reader.IsLocked(tubeId));
            ConfigureObstacles(tubeId, tube);
            m_Tubes.Add(tube);

            int count = m_Reader.GetCount(tubeId);
            for (int slot = 0; slot < count; slot++)
            {
                SpawnPal(tubeId, tube, slot, -1);
            }

            RefreshGlow(tubeId);
        }

        private void ConfigureObstacles(int tubeId, TubeView tube)
        {
            bool isGiver = m_Reader.GetKind(tubeId) == TubeKind.Giver;
            tube.ConfigureObstacles(
                m_Reader.GetBoundColor(tubeId),
                m_Reader.GetCoverColor(tubeId),
                m_Reader.IsCovered(tubeId),
                isGiver,
                m_Catalog);
            if (!isGiver)
            {
                return;
            }

            if (m_Reader.IsClosed(tubeId))
            {
                tube.CloseGiver();
            }
            else
            {
                tube.SetGiverRemaining(m_Reader.GetGiverRemaining(tubeId));
            }
        }

        private PalView SpawnPal(int tubeId, TubeView tube, int slot, int hoverIndex, bool fromGiver = false)
        {
            var data = m_Reader.GetPal(tubeId, slot);
            PalView pal = m_PalPool.Get();
            Transform palTransform = pal.transform;
            palTransform.SetParent(tube.PalAnchor, false);
            if (fromGiver)
            {
                palTransform.localPosition = tube.GetSpawnLocalPosition(slot);
            }
            else
            {
                palTransform.localPosition = hoverIndex >= 0 ? tube.GetHoverLocalPosition(hoverIndex) : tube.GetSlotLocalPosition(slot);
            }

            palTransform.localRotation = Quaternion.identity;
            pal.Configure(m_Feel.IdleSpeedMin, m_Feel.IdleSpeedMax, m_Layout.PalScale, m_Layout.AirborneZ, m_MaterialSets, m_Feel.IdleRestMin, m_Feel.IdleRestMax);
            pal.SetAirborne(false);
            if (fromGiver)
            {
                palTransform.localPosition = tube.GetSpawnLocalPosition(slot);
            }

            pal.PalId = data.PalId;
            pal.Apply(data.Color, data.IsHidden || data.Color == PalColor.Hidden, m_Catalog);
            pal.SetDimmed(m_Reader.IsLocked(tubeId));
            pal.PlayState(m_Reader.IsLocked(tubeId) ? PalVisualState.SleepIdle : PalVisualState.Idle);
            m_Mirror.Add(tubeId, pal);
            return pal;
        }

        private LayoutMetrics BuildMetrics()
        {
            return new LayoutMetrics(
                m_Layout.TubeWidth,
                m_Layout.SlotHeight,
                m_Layout.TubeBaseHeight,
                m_Layout.TubeRimHeight,
                m_Layout.SlotHeight * k_HoverHeadroomSlots,
                m_Layout.GiverWidthRatio,
                m_Layout.GiverSlotY);
        }
    }
}
