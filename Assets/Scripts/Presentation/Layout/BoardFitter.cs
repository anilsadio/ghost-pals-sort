using System;
using System.Diagnostics;
using DG.Tweening;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using MessagePipe;
using UnityEngine;
using VContainer;

namespace GhostPalsSort.Presentation.Layout
{
    // Scales and centers the board root inside the safe area, between the HUD bands. Reads the logic's board layout,
    // not the views, so it fits in the same message that starts a level (before its first frame). The extra tube
    // refits animated, blocking input until the board has settled.
    public sealed class BoardFitter : MonoBehaviour, IFlightCeiling
    {
        [SerializeField] private Transform m_BoardRoot;
        [SerializeField] private Camera m_Camera;

        private readonly Vector2[] m_Positions = new Vector2[BoardLayout.k_MaxTubes];
        private readonly int[] m_Capacities = new int[BoardLayout.k_MaxTubes];
        private readonly ITubeShape[] m_Shapes = new ITubeShape[BoardLayout.k_MaxTubes];
        private readonly Vector2[] m_ShelfPositions = new Vector2[BoardLayout.k_MaxShelfSlots];
        private readonly float[] m_ShelfWidths = new float[BoardLayout.k_MaxShelfSlots];

        private IBoardLayout m_Board;
        private BoardLayoutConfig m_Layout;
        private FlowConfig m_Flow;
        private IInputGate m_Gate;
        private IDisposable m_Subscriptions;
        private Sequence m_RefitTween;
        private TweenCallback m_OnRefitEnded;
        private bool m_Blocking;
        private bool m_ShelfCapWarned;

        private void OnDisable()
        {
            KillRefit();
        }

        private void OnDestroy()
        {
            m_Subscriptions?.Dispose();
            KillRefit();
        }

        [Inject]
        public void Construct(IBoardLayout board, BoardLayoutConfig layout, FlowConfig flow, IInputGate gate,
            ISubscriber<LevelStartedMessage> levelStarted, ISubscriber<ExtraTubeAddedMessage> extraTubeAdded,
            ISubscriber<ScreenChangedMessage> screenChanged)
        {
            m_Board = board;
            m_Layout = layout;
            m_Flow = flow;
            m_Gate = gate;
            m_OnRefitEnded = ReleaseBlock;

            var bag = DisposableBag.CreateBuilder();
            levelStarted.Subscribe(OnLevelStarted).AddTo(bag);
            extraTubeAdded.Subscribe(OnExtraTubeAdded).AddTo(bag);
            screenChanged.Subscribe(OnScreenChanged).AddTo(bag);
            m_Subscriptions = bag.Build();
        }

        private void OnLevelStarted(LevelStartedMessage message)
        {
            FitNow();
        }

        private void OnExtraTubeAdded(ExtraTubeAddedMessage message)
        {
            Refit();
        }

        private void OnScreenChanged(ScreenChangedMessage message)
        {
            if (!isActiveAndEnabled || m_Camera == null || m_Board.TubeCount == 0)
            {
                return;
            }

            FitNow();
        }

        private void FitNow()
        {
            KillRefit();
            FitResult fit = ComputeFit();
            m_BoardRoot.localScale = new Vector3(fit.Scale, fit.Scale, 1f);
            m_BoardRoot.position = new Vector3(fit.Offset.x, fit.Offset.y, m_BoardRoot.position.z);
        }

        private void Refit()
        {
            KillRefit();
            FitResult fit = ComputeFit();
            var targetPosition = new Vector3(fit.Offset.x, fit.Offset.y, m_BoardRoot.position.z);
            var targetScale = new Vector3(fit.Scale, fit.Scale, 1f);
            float duration = m_Flow.RefitDuration;

            m_Gate.Block(InputBlockReason.Refit);
            m_Blocking = true;
            m_RefitTween = DOTween.Sequence();
            m_RefitTween.Join(m_BoardRoot.DOScale(targetScale, duration));
            m_RefitTween.Join(m_BoardRoot.DOMove(targetPosition, duration));
            m_RefitTween.OnComplete(m_OnRefitEnded);
            m_RefitTween.OnKill(m_OnRefitEnded);
        }

        private FitResult ComputeFit()
        {
            int count = Mathf.Min(m_Board.TubeCount, BoardLayout.k_MaxTubes);
            for (int tubeId = 0; tubeId < count; tubeId++)
            {
                m_Positions[tubeId] = new Vector2(m_Board.GetTubeX(tubeId), m_Board.GetTubeY(tubeId));
                m_Capacities[tubeId] = m_Board.GetCapacity(tubeId);
                m_Shapes[tubeId] = TubeShapes.For(m_Board.GetKind(tubeId));
            }

            int shelfCount = m_Board.ShelfCount;
            if (shelfCount > BoardLayout.k_MaxShelves)
            {
                WarnShelfCap(shelfCount);
                shelfCount = BoardLayout.k_MaxShelves;
            }

            for (int shelfIndex = 0; shelfIndex < shelfCount; shelfIndex++)
            {
                m_ShelfPositions[shelfIndex] = new Vector2(m_Board.GetShelfX(shelfIndex), m_Board.GetShelfY(shelfIndex));
                m_ShelfWidths[shelfIndex] = m_Board.GetShelfWidth(shelfIndex);
            }

            LayoutMetrics metrics = m_Layout.ToMetrics();
            shelfCount = AddExtraTubeShelf(count, shelfCount, metrics);

            Rect bounds = BoardLayout.BoardBounds(
                new ReadOnlySpan<Vector2>(m_Positions, 0, count),
                new ReadOnlySpan<int>(m_Capacities, 0, count),
                new ReadOnlySpan<ITubeShape>(m_Shapes, 0, count),
                metrics,
                new ReadOnlySpan<Vector2>(m_ShelfPositions, 0, shelfCount),
                m_Layout.ShelfWidthRatio,
                new ReadOnlySpan<float>(m_ShelfWidths, 0, shelfCount));

            return BoardLayout.FitBoard(bounds, GetSafeWorldRect(), m_Layout.SidePadding,
                m_Layout.HudTopBandToWidth, m_Layout.HudBottomBandToWidth, m_Layout.MinBoardScale);
        }

        private int AddExtraTubeShelf(int tubeCount, int shelfCount, LayoutMetrics metrics)
        {
            for (int tubeId = 0; tubeId < tubeCount; tubeId++)
            {
                if (m_Board.GetKind(tubeId) != TubeKind.Reserve)
                {
                    continue;
                }

                bool added = ExtraTubeShelf.TryPlan(
                    new ReadOnlySpan<Vector2>(m_ShelfPositions, 0, shelfCount),
                    new ReadOnlySpan<float>(m_ShelfWidths, 0, shelfCount),
                    m_Positions[tubeId], metrics, m_Layout.ShelfWidthRatio, out Vector2 shelfPosition);
                if (added)
                {
                    m_ShelfPositions[shelfCount] = shelfPosition;
                    m_ShelfWidths[shelfCount] = 1f;
                    shelfCount++;
                }
            }

            return shelfCount;
        }

        public float WorldTopY
        {
            get
            {
                Rect safe = GetSafeWorldRect();
                return safe.yMax - safe.width * m_Layout.HudTopBandToWidth;
            }
        }

        private Rect GetSafeWorldRect()
        {
            Rect safe = SafeAreaMath.Normalize(Screen.safeArea, new Vector2(m_Camera.pixelWidth, m_Camera.pixelHeight));
            Vector3 min = m_Camera.ViewportToWorldPoint(new Vector3(safe.xMin, safe.yMin, 0f));
            Vector3 max = m_Camera.ViewportToWorldPoint(new Vector3(safe.xMax, safe.yMax, 0f));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        [Conditional("UNITY_EDITOR")]
        private void WarnShelfCap(int shelfCount)
        {
            if (m_ShelfCapWarned)
            {
                return;
            }

            m_ShelfCapWarned = true;
            UnityEngine.Debug.LogWarning($"Level has {shelfCount} shelves; only the first {BoardLayout.k_MaxShelves} are drawn and fitted.");
        }

        private void ReleaseBlock()
        {
            m_RefitTween = null;
            if (!m_Blocking)
            {
                return;
            }

            m_Blocking = false;
            m_Gate.Unblock(InputBlockReason.Refit);
        }

        private void KillRefit()
        {
            if (m_RefitTween != null && m_RefitTween.IsActive())
            {
                m_RefitTween.Kill();
            }

            m_RefitTween = null;
            ReleaseBlock();
        }
    }
}
