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

        private Sequence m_Sequence;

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
        }

        private void OnDestroy()
        {
            KillSequence();
        }

        public void Show(float delay)
        {
            KillSequence();
            m_CanvasGroup.alpha = 0f;
            m_CanvasGroup.interactable = false;
            m_CanvasGroup.blocksRaycasts = true;
            m_Content.localScale = Vector3.one * m_StartScale;

            m_Sequence = DOTween.Sequence().SetUpdate(true).SetDelay(delay);
            m_Sequence.Append(m_CanvasGroup.DOFade(1f, m_ShowDuration));
            m_Sequence.Join(m_Content.DOScale(1f, m_ShowDuration).SetEase(Ease.OutBack));
            m_Sequence.OnComplete(SetInteractive);
        }

        public void HideImmediate()
        {
            KillSequence();
            ApplyHidden();
        }

        private void SetInteractive()
        {
            m_Sequence = null;
            m_CanvasGroup.interactable = true;
            m_CanvasGroup.blocksRaycasts = true;
        }

        private void ApplyHidden()
        {
            m_CanvasGroup.alpha = 0f;
            m_CanvasGroup.interactable = false;
            m_CanvasGroup.blocksRaycasts = false;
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
