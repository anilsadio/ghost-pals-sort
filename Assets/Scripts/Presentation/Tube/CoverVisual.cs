using DG.Tweening;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    public sealed class CoverVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer m_SymbolRenderer;
        [SerializeField] private Renderer m_ClothRenderer;
        [SerializeField] private float m_LiftDistance = 1.2f;
        [SerializeField] private float m_LiftDuration = 0.4f;

        private Sequence m_Lift;
        private TweenCallback m_OnLifted;
        private Vector3 m_HomePosition;
        private Vector3 m_HomeScale = Vector3.one;
        private bool m_HomeCached;

        public void Show(PalColor requiredColor, PalCatalog catalog)
        {
            CacheHome();
            KillLift();
            Restore();
            gameObject.SetActive(true);
            if (catalog == null || !catalog.TryGet(requiredColor, out PalCatalog.ColorVisual visual))
            {
                return;
            }

            if (m_SymbolRenderer != null)
            {
                m_SymbolRenderer.sprite = visual.Symbol;
            }

            if (m_ClothRenderer != null && visual.CoverMaterial != null)
            {
                m_ClothRenderer.sharedMaterial = visual.CoverMaterial;
            }
        }

        public void Lift()
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            CacheHome();
            KillLift();
            m_OnLifted ??= OnLifted;
            m_Lift = DOTween.Sequence();
            m_Lift.Append(transform.DOLocalMoveY(m_HomePosition.y + m_LiftDistance, m_LiftDuration).SetEase(Ease.OutQuad));
            m_Lift.Join(transform.DOScale(Vector3.zero, m_LiftDuration).SetEase(Ease.InQuad));
            m_Lift.OnComplete(m_OnLifted);
        }

        public void Hide()
        {
            KillLift();
            if (m_HomeCached)
            {
                Restore();
            }

            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            KillLift();
        }

        private void OnLifted()
        {
            m_Lift = null;
            gameObject.SetActive(false);
            Restore();
        }

        private void CacheHome()
        {
            if (m_HomeCached)
            {
                return;
            }

            m_HomePosition = transform.localPosition;
            m_HomeScale = transform.localScale;
            m_HomeCached = true;
        }

        private void Restore()
        {
            transform.localPosition = m_HomePosition;
            transform.localScale = m_HomeScale;
        }

        private void KillLift()
        {
            if (m_Lift == null)
            {
                return;
            }

            m_Lift.Kill();
            m_Lift = null;
        }
    }
}
