using System.Diagnostics;
using DG.Tweening;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Session;
using UnityEngine;
using VContainer;

namespace GhostPalsSort.Presentation.Layout
{
    public sealed class BoardFitter : MonoBehaviour
    {
        private const int k_MaxTubes = 32;

        [SerializeField] private Transform m_BoardRoot;
        [SerializeField] private Camera m_Camera;

        private readonly Vector2[] m_Positions = new Vector2[k_MaxTubes];
        private readonly int[] m_Capacities = new int[k_MaxTubes];
        private readonly Vector2[] m_ShelfPositions = new Vector2[BoardLayout.k_MaxShelves];
        private readonly float[] m_ShelfWidthScales = new float[BoardLayout.k_MaxShelves];

        private IBoardReader m_Board;
        private BoardLayoutConfig m_Layout;
        private GameFeelConfig m_GameFeel;
        private IInputGate m_Gate;
        private Sequence m_RefitTween;
        private bool m_Blocking;
        private bool m_ShelfCapWarned;
        private Rect m_LastSafeArea;
        private Vector2Int m_LastResolution;

        [Inject]
        public void Construct(IBoardReader board, BoardLayoutConfig layout, GameFeelConfig gameFeel, IInputGate gate)
        {
            m_Board = board;
            m_Layout = layout;
            m_GameFeel = gameFeel;
            m_Gate = gate;
        }

        private void LateUpdate()
        {
            Rect safeArea = Screen.safeArea;
            var resolution = new Vector2Int(Screen.width, Screen.height);
            if (safeArea == m_LastSafeArea && resolution == m_LastResolution)
            {
                return;
            }

            bool firstFrame = m_LastResolution == Vector2Int.zero;
            m_LastSafeArea = safeArea;
            m_LastResolution = resolution;
            if (!firstFrame && m_Board.TubeCount > 0)
            {
                FitNow();
            }
        }

        private void OnDisable()
        {
            KillRefit();
        }

        private void OnDestroy()
        {
            KillRefit();
        }

        public void FitNow()
        {
            KillRefit();
            FitResultTarget(out float scale, out Vector2 offset);
            m_BoardRoot.localScale = new Vector3(scale, scale, 1f);
            m_BoardRoot.position = new Vector3(offset.x, offset.y, m_BoardRoot.position.z);
        }

        public void Refit()
        {
            KillRefit();
            FitResultTarget(out float scale, out Vector2 offset);
            var targetPosition = new Vector3(offset.x, offset.y, m_BoardRoot.position.z);
            var targetScale = new Vector3(scale, scale, 1f);
            float duration = m_GameFeel.RefitDuration;

            m_Gate.Block(InputBlockReason.Refit);
            m_Blocking = true;
            m_RefitTween = DOTween.Sequence();
            m_RefitTween.Join(m_BoardRoot.DOScale(targetScale, duration));
            m_RefitTween.Join(m_BoardRoot.DOMove(targetPosition, duration));
            m_RefitTween.OnComplete(ReleaseBlock);
            m_RefitTween.OnKill(ReleaseBlock);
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

        private void FitResultTarget(out float scale, out Vector2 offset)
        {
            int count = Mathf.Min(m_Board.TubeCount, k_MaxTubes);
            for (int tubeId = 0; tubeId < count; tubeId++)
            {
                m_Positions[tubeId] = new Vector2(m_Board.GetTubeX(tubeId), m_Board.GetTubeY(tubeId));
                m_Capacities[tubeId] = m_Board.GetCapacity(tubeId);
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
                m_ShelfWidthScales[shelfIndex] = m_Board.GetShelfWidthScale(shelfIndex);
            }

            LayoutMetrics metrics = BoardLayout.Metrics(m_Layout.TubeWidth, m_Layout.SlotHeight, m_Layout.TubeBaseHeight, m_Layout.TubeRimHeight);
            Rect bounds = BoardLayout.BoardBounds(
                new System.ReadOnlySpan<Vector2>(m_Positions, 0, count),
                new System.ReadOnlySpan<int>(m_Capacities, 0, count),
                metrics,
                new System.ReadOnlySpan<Vector2>(m_ShelfPositions, 0, shelfCount),
                m_Board.TubeScale > 0f ? m_Layout.ShelfWidthRatio / m_Board.TubeScale : m_Layout.ShelfWidthRatio,
                new System.ReadOnlySpan<float>(m_ShelfWidthScales, 0, shelfCount));

            FitResult fit = BoardLayout.FitBoard(bounds, GetSafeWorldRect(), m_Layout.SidePadding,
                m_Layout.HudTopMarginFraction, m_Layout.HudBottomMarginFraction, m_Layout.MinBoardScale,
                m_Layout.MaxBoardScale * m_Board.TubeScale, metrics.HoverHeadroom);
            scale = fit.Scale;
            offset = fit.Offset;
        }

        private Rect GetSafeWorldRect()
        {
            Rect safe = Screen.safeArea;
            float screenWidth = Mathf.Max(1f, Screen.width);
            float screenHeight = Mathf.Max(1f, Screen.height);
            Vector3 min = m_Camera.ViewportToWorldPoint(new Vector3(safe.xMin / screenWidth, safe.yMin / screenHeight, 0f));
            Vector3 max = m_Camera.ViewportToWorldPoint(new Vector3(safe.xMax / screenWidth, safe.yMax / screenHeight, 0f));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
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
