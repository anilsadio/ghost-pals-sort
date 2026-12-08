using System;
using DG.Tweening;
using UnityEngine;

namespace GhostPalsSort.Presentation.Ui
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PopupView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup m_CanvasGroup;
        [SerializeField] private RectTransform m_Content;
        [SerializeField, Min(0f)] private float m_ShowDuration = 0.25f;
        [SerializeField, Range(0.1f, 1f)] private float m_StartScale = 0.8f;
        [SerializeField, Min(0f)] private float m_HideDuration = 0.15f;
        [Tooltip("Looping idle tweens that run only while the popup is shown.")]
        [SerializeField] private UiIdleMotion[] m_IdleMotions = new UiIdleMotion[0];

        private Sequence m_Sequence;

        public bool IsShown { get; private set; }

        public event Action Hidden;

        private void Awake()
        {
            if (m_CanvasGroup == null)
            {
                m_CanvasGroup = GetComponent<CanvasGroup>();
            }

            ApplyHidden();
        }

        private void OnDisable()
        {
            KillSequence();
            if (!IsShown)
            {
                // A Hide() fade cut short must not leave the popup half visible.
                ApplyHidden();
            }
        }

        private void OnDestroy()
        {
            KillSequence();
            Hidden = null;
        }

        public void Show(float delay)
        {
            KillSequence();
            m_CanvasGroup.alpha = 0f;
            m_CanvasGroup.interactable = false;
            m_CanvasGroup.blocksRaycasts = true;
            m_Content.localScale = Vector3.one * m_StartScale;
            IsShown = true;
            PlayIdleMotions();

            m_Sequence = DOTween.Sequence().SetUpdate(true).SetDelay(delay);
            m_Sequence.Append(m_CanvasGroup.DOFade(1f, m_ShowDuration));
            m_Sequence.Join(m_Content.DOScale(1f, m_ShowDuration).SetEase(Ease.OutBack));
            m_Sequence.OnComplete(SetInteractive);
        }

        public void Hide()
        {
            if (!IsShown)
            {
                return;
            }

            KillSequence();
            IsShown = false;
            m_CanvasGroup.interactable = false;
            m_CanvasGroup.blocksRaycasts = false;

            m_Sequence = DOTween.Sequence().SetUpdate(true);
            m_Sequence.Append(m_CanvasGroup.DOFade(0f, m_HideDuration));
            m_Sequence.Join(m_Content.DOScale(m_StartScale, m_HideDuration).SetEase(Ease.InBack));
            m_Sequence.OnComplete(OnHidden);
        }

        public void HideImmediate()
        {
            KillSequence();
            ApplyHidden();
        }

        private void OnHidden()
        {
            m_Sequence = null;
            ApplyHidden();
            Hidden?.Invoke();
        }

        private void SetInteractive()
        {
            m_Sequence = null;
            m_CanvasGroup.interactable = true;
            m_CanvasGroup.blocksRaycasts = true;
        }

        private void ApplyHidden()
        {
            IsShown = false;
            StopIdleMotions();
            m_CanvasGroup.alpha = 0f;
            m_CanvasGroup.interactable = false;
            m_CanvasGroup.blocksRaycasts = false;
        }

        private void PlayIdleMotions()
        {
            for (int motionIndex = 0; motionIndex < m_IdleMotions.Length; motionIndex++)
            {
                m_IdleMotions[motionIndex].Play();
            }
        }

        private void StopIdleMotions()
        {
            for (int motionIndex = 0; motionIndex < m_IdleMotions.Length; motionIndex++)
            {
                m_IdleMotions[motionIndex].Stop();
            }
        }

        private void KillSequence()
        {
            if (m_Sequence != null)
            {
                m_Sequence.Kill();
                m_Sequence = null;
            }
        }
    }
}
