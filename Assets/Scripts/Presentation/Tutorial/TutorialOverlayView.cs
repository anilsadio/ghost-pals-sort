using System;
using GhostPalsSort.Config;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Presentation.Board;
using GhostPalsSort.Presentation.Layout;
using GhostPalsSort.Presentation.Pooling;
using GhostPalsSort.Presentation.Tube;
using MessagePipe;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace GhostPalsSort.Presentation.Tutorial
{
    // The tutorial overlay: a hand that taps in place over a tube, a message under the board, and check/cross marks above
    // tubes. Positions come from the tube views through the camera, so they are recomputed when the screen changes.
    // Nothing here takes input: every graphic has its raycast target off.
    public sealed class TutorialOverlayView : MonoBehaviour, ITutorialView
    {
        private const int k_MarkPrewarm = 4;
        private const int k_NoTube = -1;

        [SerializeField] private RectTransform m_Root;
        [SerializeField] private Camera m_Camera;
        [SerializeField] private TMP_Text m_Message;
        [SerializeField] private RectTransform m_Hand;
        [SerializeField] private Image m_MarkTemplate;
        [SerializeField] private Sprite m_CheckSprite;
        [SerializeField] private Sprite m_CrossSprite;
        [Tooltip("Hand tip height inside the tube, as a fraction of the way up to the rim.")]
        [SerializeField, Range(0f, 1f)] private float m_HandHeightFraction = 0.4f;
        [Tooltip("Canvas units between the lowest tube base and the message's center.")]
        [SerializeField, Range(0.3f, 1f)] private float m_MarkWidthRatio = 0.8f;
        [SerializeField, Min(0f)] private float m_MarkLift = 20f;
        [SerializeField, Range(0.5f, 1f)] private float m_PressScale = 0.85f;
        [SerializeField, Min(0f)] private float m_PressDip = 14f;
        [SerializeField, Min(0.1f)] private float m_PressSeconds = 0.45f;

        private readonly Image[] m_Marks = new Image[BoardLayout.k_MaxTubes];
        private readonly bool[] m_MarkValid = new bool[BoardLayout.k_MaxTubes];

        private BoardView m_Board;
        private TutorialConfig m_Config;
        private ComponentPool<Image> m_MarkPool;
        private IDisposable m_Subscription;
        private Sequence m_Press;
        private string m_Text = string.Empty;
        private int m_HandTube = k_NoTube;
        private bool m_Settled;

        [Inject]
        public void Construct(BoardView board, TutorialConfig config, ISubscriber<ScreenChangedMessage> screenChanged)
        {
            m_Board = board;
            m_Config = config;
            m_Subscription = screenChanged.Subscribe(OnScreenChanged);
        }

        private void Awake()
        {
            m_MarkPool = new ComponentPool<Image>(m_MarkTemplate, m_Root, k_MarkPrewarm);
            m_MarkPool.Prewarm();
            HideAll();
        }

        private void OnDestroy()
        {
            m_Subscription?.Dispose();
            KillPress();
            m_MarkPool?.Dispose();
        }

        public void SetMessage(string message)
        {
            m_Text = message ?? string.Empty;
            m_Message.text = m_Text;
            QueueSettle();
        }

        public void SetHand(int tubeId)
        {
            m_HandTube = tubeId;
            KillPress();
            m_Hand.gameObject.SetActive(false);
            QueueSettle();
        }

        public void ClearHand()
        {
            m_HandTube = k_NoTube;
            KillPress();
            m_Hand.gameObject.SetActive(false);
        }

        public void ShowMark(int tubeId, bool valid)
        {
            if (tubeId < 0 || tubeId >= m_Marks.Length)
            {
                return;
            }

            if (FindTube(tubeId) == null)
            {
                return;
            }

            if (m_Marks[tubeId] == null)
            {
                m_Marks[tubeId] = m_MarkPool.Rent();
            }

            m_MarkValid[tubeId] = valid;
            m_Marks[tubeId].sprite = valid ? m_CheckSprite : m_CrossSprite;
            LayoutMark(tubeId);
        }

        public void ClearMarks()
        {
            for (int tubeId = 0; tubeId < m_Marks.Length; tubeId++)
            {
                if (m_Marks[tubeId] != null)
                {
                    m_MarkPool.Return(m_Marks[tubeId]);
                    m_Marks[tubeId] = null;
                }
            }
        }

        public void HideAll()
        {
            m_Text = string.Empty;
            m_Message.text = string.Empty;
            m_Message.gameObject.SetActive(false);
            ClearHand();
            ClearMarks();
            m_Settled = false;
        }

        private void OnScreenChanged(ScreenChangedMessage message)
        {
            if (m_Settled)
            {
                Layout();
            }
        }

        // The board may not have spawned or fitted yet when the level-start message reaches us, so the first
        // layout waits a frame; the hand and message stay hidden until then.
        private void QueueSettle()
        {
            m_Settled = false;
            SettleAsync().Forget();
        }

        private async UniTaskVoid SettleAsync()
        {
            await UniTask.NextFrame(this.GetCancellationTokenOnDestroy());
            if (m_Settled || (m_Text.Length == 0 && m_HandTube == k_NoTube))
            {
                return;
            }

            m_Settled = true;
            Layout();
        }

        private void Layout()
        {
            LayoutMessage();
            LayoutHand();
            for (int tubeId = 0; tubeId < m_Marks.Length; tubeId++)
            {
                if (m_Marks[tubeId] != null)
                {
                    LayoutMark(tubeId);
                }
            }
        }

        private void LayoutMessage()
        {
            bool show = m_Text.Length > 0 && m_Board.Tubes.Count > 0;
            m_Message.gameObject.SetActive(show);
            if (!show)
            {
                return;
            }

            float lowest = float.MaxValue;
            for (int tubeIndex = 0; tubeIndex < m_Board.Tubes.Count; tubeIndex++)
            {
                lowest = Mathf.Min(lowest, ToCanvas(m_Board.Tubes[tubeIndex].transform.position).y);
            }

            var rect = (RectTransform)m_Message.transform;
            rect.anchoredPosition = new Vector2(0f, lowest - m_Config.MessageDropBelowBoard);
        }

        private void LayoutHand()
        {
            KillPress();
            TubeView tube = FindTube(m_HandTube);
            if (tube == null)
            {
                m_Hand.gameObject.SetActive(false);
                return;
            }

            Vector2 tip = ToCanvas(tube.transform.TransformPoint(new Vector3(0f, tube.RimTopLocalY * m_HandHeightFraction, 0f)));
            m_Hand.gameObject.SetActive(true);
            m_Hand.localScale = Vector3.one;
            m_Hand.anchoredPosition = tip;

            // Press, lift, rest: the tip dips and the hand shrinks a touch, then waits as long again.
            float half = m_PressSeconds * 0.5f;
            m_Press = DOTween.Sequence()
                .Append(m_Hand.DOScale(m_PressScale, half).SetEase(Ease.OutQuad))
                .Join(m_Hand.DOAnchorPos(tip + new Vector2(0f, -m_PressDip), half).SetEase(Ease.OutQuad))
                .Append(m_Hand.DOScale(1f, half).SetEase(Ease.InOutQuad))
                .Join(m_Hand.DOAnchorPos(tip, half).SetEase(Ease.InOutQuad))
                .AppendInterval(m_PressSeconds)
                .SetLoops(-1)
                .SetLink(gameObject);
        }

        private void LayoutMark(int tubeId)
        {
            TubeView tube = FindTube(tubeId);
            Image mark = m_Marks[tubeId];
            if (tube == null || mark == null)
            {
                return;
            }

            Vector3 rim = tube.transform.TransformPoint(new Vector3(0f, tube.RimTopLocalY, 0f));
            float pixelsPerUnit = Mathf.Abs(ToCanvas(tube.transform.TransformPoint(Vector3.right)).x
                - ToCanvas(tube.transform.TransformPoint(Vector3.zero)).x);
            float width = tube.GetBoardRect(0f).width * pixelsPerUnit * m_MarkWidthRatio;
            Sprite sprite = mark.sprite;
            float aspect = sprite != null ? sprite.rect.height / sprite.rect.width : 1f;
            var rect = (RectTransform)mark.transform;
            rect.sizeDelta = new Vector2(width, width * aspect);
            rect.anchoredPosition = ToCanvas(rim) + new Vector2(0f, m_MarkLift + width * aspect * 0.5f);
        }

        private TubeView FindTube(int tubeId)
        {
            if (tubeId < 0 || tubeId >= m_Board.Tubes.Count)
            {
                return null;
            }

            TubeView tube = m_Board.Tubes[tubeId];
            return tube != null && tube.TubeId == tubeId ? tube : null;
        }

        private Vector2 ToCanvas(Vector3 world)
        {
            Vector2 screen = m_Camera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(m_Root, screen, null, out Vector2 local);
            return local;
        }

        private void KillPress()
        {
            if (m_Press != null)
            {
                m_Press.Kill();
                m_Press = null;
            }
        }
    }
}
