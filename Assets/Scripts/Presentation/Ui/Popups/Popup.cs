using System;
using DG.Tweening;
using UnityEngine;

namespace GhostPalsSort.Presentation.Ui.Popups
{
    // Base of every popup. Created once by PopupService from its catalog prefab, then reused; inactive while hidden.
    // Owns the show / hide tweens (fade + scale on the content) and the idle motions that loop while it is shown.
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class Popup : MonoBehaviour
    {
        [SerializeField] private CanvasGroup m_CanvasGroup;
        [SerializeField] private RectTransform m_Content;
        [SerializeField, Min(0f)] private float m_ShowDuration = 0.25f;
        [SerializeField, Range(0.1f, 1f)] private float m_StartScale = 0.8f;
        [SerializeField, Min(0f)] private float m_HideDuration = 0.15f;
        [Tooltip("Looping idle tweens that run only while the popup is shown.")]
        [SerializeField] private UiIdleMotion[] m_IdleMotions = new UiIdleMotion[0];

        private Sequence m_Sequence;
        private bool m_Shown;
        private bool m_Concealed;

        public bool IsOpen { get; private set; }

        public virtual bool HidesPreviousOnShow => false;

        public event Action<Popup> Closed;

        public event Action<Popup> Hidden;

        protected virtual void Awake()
        {
            if (m_CanvasGroup == null)
            {
                m_CanvasGroup = GetComponent<CanvasGroup>();
            }

            ApplyHidden();
        }

        protected virtual void OnDisable()
        {
            KillSequence();
            if (!m_Shown)
            {
                // A hide fade cut short must not leave the popup half visible.
                ApplyHidden();
            }
        }

        protected virtual void OnDestroy()
        {
            KillSequence();
            Closed = null;
            Hidden = null;
        }

        public void Open(float delay)
        {
            if (IsOpen && !m_Concealed)
            {
                return;
            }

            m_Concealed = false;
            gameObject.SetActive(true);
            if (!IsOpen)
            {
                IsOpen = true;
                OnOpening();
            }

            PlayShow(delay);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            MarkClosed();
            if (m_Shown && gameObject.activeSelf)
            {
                PlayHide();
            }
            else
            {
                Deactivate();
            }
        }

        public void CloseImmediate()
        {
            if (IsOpen)
            {
                MarkClosed();
            }

            KillSequence();
            ApplyHidden();
            Deactivate();
        }

        // Hidden without closing, because a popup shown above it hides the one below.
        public void Conceal()
        {
            if (!IsOpen)
            {
                return;
            }

            m_Concealed = true;
            KillSequence();
            ApplyHidden();
            gameObject.SetActive(false);
        }

        // Shown again once the popup above it closed; does nothing unless it was concealed.
        public void Reveal()
        {
            if (!m_Concealed)
            {
                return;
            }

            m_Concealed = false;
            gameObject.SetActive(true);
            PlayShow(0f);
        }

        protected virtual void OnOpening()
        {
        }

        protected virtual void OnClosed()
        {
        }

        private void PlayShow(float delay)
        {
            KillSequence();
            m_CanvasGroup.alpha = 0f;
            m_CanvasGroup.interactable = false;
            m_CanvasGroup.blocksRaycasts = true;
            m_Content.localScale = Vector3.one * m_StartScale;
            m_Shown = true;
            PlayIdleMotions();

            m_Sequence = DOTween.Sequence().SetUpdate(true).SetDelay(delay);
            m_Sequence.Append(m_CanvasGroup.DOFade(1f, m_ShowDuration));
            m_Sequence.Join(m_Content.DOScale(1f, m_ShowDuration).SetEase(Ease.OutBack));
            m_Sequence.OnComplete(SetInteractive);
        }

        private void PlayHide()
        {
            KillSequence();
            m_Shown = false;
            m_CanvasGroup.interactable = false;
            m_CanvasGroup.blocksRaycasts = false;

            m_Sequence = DOTween.Sequence().SetUpdate(true);
            m_Sequence.Append(m_CanvasGroup.DOFade(0f, m_HideDuration));
            m_Sequence.Join(m_Content.DOScale(m_StartScale, m_HideDuration).SetEase(Ease.InBack));
            m_Sequence.OnComplete(OnHideComplete);
        }

        private void OnHideComplete()
        {
            m_Sequence = null;
            ApplyHidden();
            if (!IsOpen)
            {
                Deactivate();
            }
        }

        private void SetInteractive()
        {
            m_Sequence = null;
            m_CanvasGroup.interactable = true;
            m_CanvasGroup.blocksRaycasts = true;
        }

        private void ApplyHidden()
        {
            m_Shown = false;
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

        private void MarkClosed()
        {
            IsOpen = false;
            m_Concealed = false;
            OnClosed();
            Closed?.Invoke(this);
        }

        private void Deactivate()
        {
            gameObject.SetActive(false);
            Hidden?.Invoke(this);
        }
    }
}
