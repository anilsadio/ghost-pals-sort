using System;
using System.Collections.Generic;
using System.Diagnostics;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Presentation.Fx;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Pal;
using GhostPalsSort.Presentation.Tube;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace GhostPalsSort.Presentation.Board
{
    // The animated board. Logic is already done when a message arrives: BoardView updates its mirror at once and
    // asks the director to animate toward it; BoardSettleTracker decides when reveals, locks, covers and the win
    // presentation may follow.
    public sealed class BoardView : MonoBehaviour, IPalMotionListener, ITubeHitTarget
    {
        [SerializeField] private PalView m_PalPrefab;
        [SerializeField] private TubeView m_TubePrefab;
        [SerializeField] private Transform m_BoardRoot;
        [SerializeField] private Transform m_PalPoolRoot;
        [SerializeField] private Transform m_TubePoolRoot;
        [SerializeField] private SelectionFxView m_SelectionFx;
        [SerializeField] private ShelfView m_ShelfPrefab;
        [SerializeField] private Transform m_ShelvesRoot;
        [SerializeField] private CoverVisual m_CoverPartPrefab;
        [SerializeField] private GiverVisual m_GiverPartPrefab;
        [SerializeField] private ColorLabelVisual m_ColorLabelPartPrefab;
        [SerializeField] private TubeCapVisual m_CapPartPrefab;
        [SerializeField] private ReserveBadgeVisual m_ReserveBadgePartPrefab;
        [SerializeField] private PalTrailFx m_PalTrailPrefab;
        [SerializeField] private Transform m_TrailPoolRoot;

        private readonly BoardSettleTracker m_Settle = new(BoardLayout.k_MaxTubes, BoardSpawner.k_PalPoolSize);

        private IBoardReader m_Reader;
        private MotionConfig m_Motion;
        private PalLandFeedback m_LandFeedback;
        private IPublisher<WinPresentationDoneMessage> m_WinDonePublisher;
        private BoardSpawner m_Spawner;
        private PalMotionDirector m_Director;
        private IDisposable m_Subscriptions;
        private Action<PalView, PalColor> m_RevealNow;
        private int m_LastFastForwardFrame = -1;
        private bool m_AssertPending;

        public IReadOnlyList<TubeView> Tubes => m_Spawner.Tubes;

        // The animated board has caught up with the model: no Pal motion runs and none is between tubes.
        public bool IsIdle => m_Director.IsIdle && m_Settle.AllSettled;

        private BoardMirror Mirror => m_Spawner.Mirror;

        private void OnDestroy()
        {
            m_Subscriptions?.Dispose();
            if (m_Director != null)
            {
                m_Director.KillAll();
            }

            m_Spawner?.Dispose();
        }

        [Inject]
        public void Construct(
            IBoardReader reader,
            MotionConfig motion,
            BoardLayoutConfig layout,
            PalCatalog catalog,
            PalLandFeedback landFeedback,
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
            m_Motion = motion;
            m_LandFeedback = landFeedback;
            m_WinDonePublisher = winDonePublisher;
            m_Spawner = new BoardSpawner(
                new BoardSpawnerSetup(m_PalPrefab, m_TubePrefab, m_ShelfPrefab, m_BoardRoot, m_ShelvesRoot, m_PalPoolRoot, m_TubePoolRoot,
                    m_CoverPartPrefab, m_GiverPartPrefab, m_ColorLabelPartPrefab, m_CapPartPrefab, m_ReserveBadgePartPrefab,
                    m_PalTrailPrefab, m_TrailPoolRoot),
                reader, layout, motion, catalog);
            m_Director = new PalMotionDirector(motion, this, m_Spawner.RevealPool, m_Spawner.Trails, BoardSpawner.k_PalPoolSize);
            m_RevealNow = m_Director.Reveal;

            var bag = DisposableBag.CreateBuilder();
            levelStarted.Subscribe(OnLevelStarted).AddTo(bag);
            groupLifted.Subscribe(OnGroupLifted).AddTo(bag);
            groupDropped.Subscribe(OnGroupDropped).AddTo(bag);
            palsMoved.Subscribe(OnPalsMoved).AddTo(bag);
            palRevealed.Subscribe(OnPalRevealed).AddTo(bag);
            tubeLocked.Subscribe(OnTubeLocked).AddTo(bag);
            levelWon.Subscribe(OnLevelWon).AddTo(bag);
            extraTubeAdded.Subscribe(OnExtraTubeAdded).AddTo(bag);
            coverOpened.Subscribe(OnCoverOpened).AddTo(bag);
            giverRefilled.Subscribe(OnGiverRefilled).AddTo(bag);
            giverClosed.Subscribe(OnGiverClosed).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        public int HitTest(Vector2 boardLocal, float margin)
        {
            return TubeHitTester.Hit(boardLocal, m_Spawner.Tubes, margin);
        }

        void IPalMotionListener.OnPalLanded(int tubeId)
        {
            m_LandFeedback.OnLanded(tubeId, Time.unscaledTime);
        }

        void IPalMotionListener.OnPalSettled(int sourceTube, int targetTube)
        {
            if (sourceTube == targetTube)
            {
                return;
            }

            bool lockReady = m_Settle.Settle(sourceTube, targetTube);
            m_Settle.DrainReveals(sourceTube, m_RevealNow);
            m_Settle.DrainReveals(targetTube, m_RevealNow);
            RefreshGlow(sourceTube);
            RefreshGlow(targetTube);
            if (lockReady)
            {
                StartCompletion(targetTube);
            }

            AssertMirrorWhenSettled();
        }

        void IPalMotionListener.OnTubeCompleted(int tubeId)
        {
            m_Settle.CompletionFinished();
            OpenQueuedCovers();
            TryPublishWinDone();
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            m_Director.KillAll();
            HideSelectionFx();
            m_Settle.Reset();
            m_LandFeedback.Reset();
            m_Spawner.BeginLevel();
            for (int tubeId = 0; tubeId < m_Reader.TubeCount; tubeId++)
            {
                SpawnTube(tubeId);
            }

            m_AssertPending = true;
            AssertMirrorWhenSettled();
        }

        private void OnGroupLifted(GroupLiftedMessage message)
        {
            FastForward();
            List<PalView> pals = Mirror.GetPals(message.TubeId);
            TubeView tube = m_Spawner.Tubes[message.TubeId];
            m_Director.Lift(pals, tube, message.Count);
            if (m_SelectionFx != null)
            {
                m_SelectionFx.ShowAt(tube, pals.Count - 1, message.Count, m_Motion.SelectLift);
            }
        }

        private void OnGroupDropped(GroupDroppedMessage message)
        {
            FastForward();
            HideSelectionFx();
            m_Director.Return(Mirror.GetPals(message.TubeId), m_Spawner.Tubes[message.TubeId], message.Count);
        }

        private void OnPalsMoved(PalsMovedMessage message)
        {
            FastForward();
            HideSelectionFx();
            Mirror.MoveTop(message.FromTube, message.ToTube, message.MovedCount);
            // The top Pal of the group leaves first and settles in the lowest free slot.
            Mirror.ReverseTopKeepingIds(message.ToTube, message.MovedCount);

            List<PalView> targetPals = Mirror.GetPals(message.ToTube);
            TubeView sourceTube = m_Spawner.Tubes[message.FromTube];
            TubeView targetTube = m_Spawner.Tubes[message.ToTube];
            int baseSlot = targetPals.Count - message.MovedCount;
            for (int orderIndex = 0; orderIndex < message.MovedCount; orderIndex++)
            {
                int slot = baseSlot + orderIndex;
                m_Settle.BeginTravel(message.FromTube, message.ToTube);
                m_Director.Travel(targetPals[slot], sourceTube, targetTube, slot, orderIndex);
            }

            if (message.ReturnedCount > 0)
            {
                m_Director.Return(Mirror.GetPals(message.FromTube), sourceTube, message.ReturnedCount);
            }

            RefreshGlow(message.FromTube);
            RefreshGlow(message.ToTube);
            m_AssertPending = true;
        }

        private void OnCoverOpened(CoverOpenedMessage message)
        {
            FastForward();
            ApplyTrueColors(message.TubeId);
            m_Settle.QueueCover(message.TubeId);
            OpenQueuedCovers();
        }

        private void OnGiverRefilled(GiverRefilledMessage message)
        {
            FastForward();
            TubeView tube = m_Spawner.Tubes[message.TubeId];
            List<PalView> pals = Mirror.GetPals(message.TubeId);
            for (int stepIndex = 0; stepIndex < message.Count; stepIndex++)
            {
                int slot = pals.Count;
                PalView pal = m_Spawner.SpawnSuppliedPal(message.TubeId, slot);
                m_Director.StepOut(pal, tube, slot, stepIndex);
            }

            tube.SetGiverRemaining(message.Remaining);
            m_AssertPending = true;
        }

        private void OnGiverClosed(GiverClosedMessage message)
        {
            FastForward();
            m_Spawner.Tubes[message.TubeId].CloseGiver();
        }

        private void OnPalRevealed(PalRevealedMessage message)
        {
            FastForward();
            PalView pal = Mirror.FindPal(message.TubeId, message.PalId);
            if (pal == null)
            {
                return;
            }

            if (m_Settle.IsRevealBlocked(message.TubeId))
            {
                m_Settle.QueueReveal(message.TubeId, pal, message.Color);
                return;
            }

            m_Director.Reveal(pal, message.Color);
        }

        private void OnTubeLocked(TubeLockedMessage message)
        {
            FastForward();
            if (m_Settle.RequestLock(message.TubeId))
            {
                StartCompletion(message.TubeId);
            }
        }

        private void OnLevelWon(LevelWonMessage message)
        {
            FastForward();
            m_Settle.MarkWon();
            TryPublishWinDone();
        }

        private void OnExtraTubeAdded(ExtraTubeAddedMessage message)
        {
            FastForward();
            SpawnTube(message.TubeId);
        }

        private void SpawnTube(int tubeId)
        {
            m_Spawner.SpawnTube(tubeId);
            RefreshGlow(tubeId);
        }

        private void HideSelectionFx()
        {
            if (m_SelectionFx != null)
            {
                m_SelectionFx.Hide();
            }
        }

        // The first board message of a frame is a new tap: hurry everything still running.
        private void FastForward()
        {
            if (m_LastFastForwardFrame == Time.frameCount)
            {
                return;
            }

            m_LastFastForwardFrame = Time.frameCount;
            m_Director.FastForwardAll();
        }

        private void OpenQueuedCovers()
        {
            while (m_Settle.TryDequeueCover(out int tubeId))
            {
                m_Spawner.Tubes[tubeId].OpenCover();
                ApplyTrueColors(tubeId);
                m_Settle.DrainReveals(tubeId, m_RevealNow);
                RefreshGlow(tubeId);
            }
        }

        private void ApplyTrueColors(int tubeId)
        {
            List<PalView> pals = Mirror.GetPals(tubeId);
            int count = Mathf.Min(pals.Count, m_Reader.GetCount(tubeId));
            for (int slot = 0; slot < count; slot++)
            {
                Logic.Model.Pal data = m_Reader.GetPal(tubeId, slot);
                pals[slot].Apply(data.Color, data.IsHidden || data.Color == PalColor.Hidden);
            }
        }

        private void RefreshGlow(int tubeId)
        {
            PalColor bound = m_Reader.GetBoundColor(tubeId);
            if (bound == PalColor.None)
            {
                return;
            }

            List<PalView> pals = Mirror.GetPals(tubeId);
            bool hasColor = false;
            for (int slot = 0; slot < pals.Count && !hasColor; slot++)
            {
                hasColor = !pals[slot].IsHidden && pals[slot].PalColor == bound;
            }

            m_Spawner.Tubes[tubeId].SetColorGlow(hasColor);
        }

        private void StartCompletion(int tubeId)
        {
            m_Settle.CompletionStarted();
            m_Spawner.Tubes[tubeId].PlayCap(m_Motion.CompletionStagger * m_Reader.GetCount(tubeId));
            m_Director.Complete(Mirror.GetPals(tubeId), tubeId);
        }

        private void TryPublishWinDone()
        {
            if (m_Settle.TryConsumeWinDone())
            {
                m_WinDonePublisher.Publish(new WinPresentationDoneMessage());
            }
        }

        [Conditional("UNITY_EDITOR")]
        private void AssertMirrorWhenSettled()
        {
            if (!m_AssertPending || !m_Settle.AllSettled)
            {
                return;
            }

            m_AssertPending = false;
            Mirror.AssertMatches(m_Reader);
        }
    }
}
