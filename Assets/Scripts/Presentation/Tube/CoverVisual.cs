using DG.Tweening;
using DG.Tweening.Core;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    public sealed class CoverVisual : MonoBehaviour
    {
        [SerializeField] private float m_LiftDistance = 1.2f;
        [SerializeField] private float m_LiftDuration = 0.4f;

        [SerializeField] private SpriteRenderer m_ClothSprite;
        [SerializeField] private ColorLabelVisual m_Label;
        [SerializeField] private float m_LabelWidthRatio = 0.8f;
        [SerializeField] private float m_LabelRibbonTopFraction = 0.78f;

        private Sequence m_Lift;
        private TweenCallback m_OnLifted;
        private Vector3 m_HomePosition;
        private Vector3 m_HomeScale = Vector3.one;
        private bool m_HomeCached;
        private float m_Fade = 1f;
        private DOGetter<float> m_GetFade;
        private DOSetter<float> m_SetFade;

        public void FitSprite(float width, float height, float z)
        {
            if (m_ClothSprite == null)
            {
                return;
            }

            CacheHome();
            m_ClothSprite.size = new Vector2(width, height);
            m_ClothSprite.transform.localPosition = new Vector3(0f, 0f, z);
            m_Label.Place(width * m_LabelWidthRatio, height * m_LabelRibbonTopFraction, z - 0.01f);

            SetFade(1f);
        }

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

            m_Label.Show(visual.DisplayTint);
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
            if (m_ClothSprite != null)
            {
                m_GetFade ??= GetFade;
                m_SetFade ??= SetFade;
                m_Lift.Join(DOTween.To(m_GetFade, m_SetFade, 0f, m_LiftDuration).SetEase(Ease.InQuad));
            }
            else
            {
                m_Lift.Join(transform.DOScale(Vector3.zero, m_LiftDuration).SetEase(Ease.InQuad));
            }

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
            SetFade(1f);
        }

        private float GetFade()
        {
            return m_Fade;
        }

        private void SetFade(float fade)
        {
            m_Fade = fade;
            if (m_ClothSprite != null)
            {
                Color color = m_ClothSprite.color;
                color.a = fade;
                m_ClothSprite.color = color;
            }

            m_Label.SetAlpha(fade);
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
