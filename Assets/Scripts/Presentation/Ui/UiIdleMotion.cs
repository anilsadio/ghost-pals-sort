using DG.Tweening;
using UnityEngine;

namespace GhostPalsSort.Presentation.Ui
{
    // A looping idle tween on a UI element (flare spin, ghost bob or sway), started and stopped by its PopupView.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class UiIdleMotion : MonoBehaviour
    {
        [SerializeField] private IdleMotionKind m_Kind = IdleMotionKind.Bob;
        [Tooltip("Bob: height in canvas units. Sway: angle in degrees to each side. Spin: unused.")]
        [SerializeField] private float m_Amount = 18f;
        [Tooltip("Seconds per full cycle (a full turn for Spin).")]
        [SerializeField, Min(0.05f)] private float m_Period = 2f;

        private RectTransform m_Rect;
        private Vector2 m_RestPosition;
        private Quaternion m_RestRotation;
        private Tween m_Tween;

        // The owning PopupView may stop this motion from its own Awake, before this Awake has run.
        private void Awake()
        {
            CacheRestPose();
        }

        private void OnDestroy()
        {
            KillTween();
        }

        public void Play()
        {
            Stop();
            m_Tween = CreateTween().SetUpdate(true).SetLoops(-1, m_Kind == IdleMotionKind.Spin ? LoopType.Restart : LoopType.Yoyo);
        }

        public void Stop()
        {
            CacheRestPose();
            KillTween();
            m_Rect.anchoredPosition = m_RestPosition;
            m_Rect.localRotation = m_RestRotation;
        }

        private Tween CreateTween()
        {
            switch (m_Kind)
            {
                case IdleMotionKind.Spin:
                    return m_Rect.DOLocalRotate(new Vector3(0f, 0f, -360f), m_Period, RotateMode.LocalAxisAdd).SetEase(Ease.Linear);
                case IdleMotionKind.Sway:
                    m_Rect.localRotation = m_RestRotation * Quaternion.Euler(0f, 0f, -m_Amount);
                    return m_Rect.DOLocalRotateQuaternion(m_RestRotation * Quaternion.Euler(0f, 0f, m_Amount), m_Period * 0.5f)
                        .SetEase(Ease.InOutSine);
                default:
                    return m_Rect.DOAnchorPosY(m_RestPosition.y + m_Amount, m_Period * 0.5f).SetEase(Ease.InOutSine);
            }
        }

        private void CacheRestPose()
        {
            if (m_Rect != null)
            {
                return;
            }

            m_Rect = (RectTransform)transform;
            m_RestPosition = m_Rect.anchoredPosition;
            m_RestRotation = m_Rect.localRotation;
        }

        private void KillTween()
        {
            if (m_Tween != null)
            {
                m_Tween.Kill();
                m_Tween = null;
            }
        }
    }
}
