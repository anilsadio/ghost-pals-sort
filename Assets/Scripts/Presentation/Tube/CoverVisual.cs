using DG.Tweening;
using DG.Tweening.Core;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    // The cloth over a covered tube, with a label in the color that opens it. Lift = rise + fade, then hide.
    // Pooled: a cover can serve another tube, so its home pose is taken again on every Place.
    public sealed class CoverVisual : MonoBehaviour, IPoolable
    {
        // The label hangs just in front of the cloth.
        private const float k_LabelFrontOffsetZ = 0.01f;

        [SerializeField] private SpriteRenderer m_ClothSprite;
        [SerializeField] private ColorLabelVisual m_Label;
        [SerializeField] private float m_LabelWidthRatio = 0.8f;
        [SerializeField] private float m_LabelRibbonTopFraction = 0.78f;

        private Sequence m_Lift;
        private TweenCallback m_OnLifted;
        private DOGetter<float> m_GetFade;
        private DOSetter<float> m_SetFade;
        private Vector3 m_HomePosition;
        private float m_Fade = 1f;
        private float m_LiftDistance;
        private float m_LiftDuration;
        private bool m_HomeCached;

        private void OnDestroy()
        {
            KillLift();
        }

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            ReturnHome();
        }

        public void Place(float width, float height, float z, float liftDistance, float liftDuration)
        {
            ReturnHome();
            CacheHome();
            m_LiftDistance = liftDistance;
            m_LiftDuration = liftDuration;
            m_ClothSprite.size = new Vector2(width, height);
            m_ClothSprite.transform.localPosition = new Vector3(0f, 0f, z);
            m_Label.Place(width * m_LabelWidthRatio, height * m_LabelRibbonTopFraction, z - k_LabelFrontOffsetZ);
            SetFade(1f);
        }

        public void Show(PalColor requiredColor, PalCatalog catalog)
        {
            CacheHome();
            KillLift();
            Restore();
            gameObject.SetActive(true);
            if (catalog.TryGet(requiredColor, out PalCatalog.ColorVisual visual))
            {
                m_Label.Show(visual.DisplayTint, false);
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
            m_GetFade ??= GetFade;
            m_SetFade ??= SetFade;
            m_Lift = DOTween.Sequence();
            m_Lift.Append(transform.DOLocalMoveY(m_HomePosition.y + m_LiftDistance, m_LiftDuration).SetEase(Ease.OutQuad));
            m_Lift.Join(DOTween.To(m_GetFade, m_SetFade, 0f, m_LiftDuration).SetEase(Ease.InQuad));
            m_Lift.OnComplete(m_OnLifted);
        }

        private void OnLifted()
        {
            m_Lift = null;
            gameObject.SetActive(false);
            Restore();
        }

        // Stops a running lift and forgets the home pose, so the next CacheHome reads it afresh.
        private void ReturnHome()
        {
            KillLift();
            if (m_HomeCached)
            {
                Restore();
            }

            m_HomeCached = false;
        }

        private void CacheHome()
        {
            if (m_HomeCached)
            {
                return;
            }

            m_HomePosition = transform.localPosition;
            m_HomeCached = true;
        }

        private void Restore()
        {
            transform.localPosition = m_HomePosition;
            SetFade(1f);
        }

        private float GetFade()
        {
            return m_Fade;
        }

        private void SetFade(float fade)
        {
            m_Fade = fade;
            Color color = m_ClothSprite.color;
            color.a = fade;
            m_ClothSprite.color = color;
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
