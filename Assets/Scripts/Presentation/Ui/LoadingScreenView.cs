using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace GhostPalsSort.Presentation.Ui
{
    // Boot scene overlay shown from the first frame; fades out once the Game scene's first level is up.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class LoadingScreenView : MonoBehaviour
    {
        [SerializeField] private Canvas m_Canvas;
        [SerializeField] private CanvasGroup m_CanvasGroup;
        [SerializeField] private Image m_Art;
        [Tooltip("The screen stays at least this long so a fast load does not flash it.")]
        [SerializeField, Min(0f)] private float m_MinVisibleSeconds = 0.6f;
        [SerializeField, Min(0f)] private float m_FadeDuration = 0.3f;

        private float m_ShownAt;
        private Tween m_Fade;

        private void Awake()
        {
            m_ShownAt = Time.realtimeSinceStartup;
            m_Canvas.enabled = true;
            m_CanvasGroup.alpha = 1f;
        }

        private void OnDestroy()
        {
            m_Fade?.Kill();
        }

        public void Hide()
        {
            if (m_Fade != null || !m_Canvas.enabled)
            {
                return;
            }

            float delay = Mathf.Max(0f, m_MinVisibleSeconds - (Time.realtimeSinceStartup - m_ShownAt));
            m_Fade = m_CanvasGroup.DOFade(0f, m_FadeDuration).SetDelay(delay).SetUpdate(true).OnComplete(OnFaded);
        }

        private void OnFaded()
        {
            m_Fade = null;
            m_Canvas.enabled = false;
            // Drop the only reference to the full-screen texture so it can be unloaded.
            m_Art.sprite = null;
        }
    }
}
