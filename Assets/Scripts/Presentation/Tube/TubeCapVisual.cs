using DG.Tweening;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    // The lid a locked glass tube gets. Until it is placed, Show and Play do nothing.
    // Play: the cap pops in just above the rim, falls stretched onto the glass mouth, squashes on impact and springs back to rest. The root's
    // pivot is the cap's base, so the squash flattens it onto the rim.
    public sealed class TubeCapVisual : MonoBehaviour, IPoolable
    {
        private const float k_FallShare = 0.25f;
        private const float k_ImpactShare = 0.12f;
        private const float k_FallStretchShare = 0.5f;
        private const float k_SettleOvershoot = 1f;
        private const float k_SettlePeriod = 0.35f;

        [SerializeField] private SpriteRenderer m_CapRenderer;

        private Sequence m_Drop;
        private TweenCallback m_OnDropStart;
        private TweenCallback m_OnDropDone;
        private Vector3 m_RestPosition;
        private float m_DropHeight;
        private float m_DropDuration;
        private float m_LandSquash;
        private bool m_Placed;

        // Seconds from the start of Play's drop (after its delay) until the cap hits the rim.
        public float LandTime => m_DropDuration * k_FallShare;

        private void OnDestroy()
        {
            KillDrop();
        }

        public void Place(float restLocalY, float width, float dropHeight, float dropDuration, float landSquash, float z)
        {
            KillDrop();
            m_RestPosition = new Vector3(0f, restLocalY, z);
            m_DropHeight = dropHeight;
            m_DropDuration = dropDuration;
            m_LandSquash = landSquash;
            m_Placed = true;
            ResetPose();
            if (m_CapRenderer != null && m_CapRenderer.sprite != null)
            {
                float spriteWidth = m_CapRenderer.sprite.bounds.size.x;
                float scale = spriteWidth > 0f ? width / spriteWidth : 1f;
                m_CapRenderer.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            Hide();
            m_Placed = false;
        }

        public void Show()
        {
            if (!m_Placed)
            {
                return;
            }

            KillDrop();
            ResetPose();
            gameObject.SetActive(true);
        }

        public void Play(float delay)
        {
            if (!m_Placed)
            {
                return;
            }

            KillDrop();
            gameObject.SetActive(false);
            Transform self = transform;
            float stretch = m_LandSquash * k_FallStretchShare;
            self.localPosition = m_RestPosition + new Vector3(0f, m_DropHeight, 0f);
            self.localScale = new Vector3(1f - stretch, 1f + stretch, 1f);
            float fall = m_DropDuration * k_FallShare;
            float impact = m_DropDuration * k_ImpactShare;
            float settle = Mathf.Max(0f, m_DropDuration - fall - impact);

            m_OnDropStart ??= OnDropStart;
            m_OnDropDone ??= ClearDrop;
            // The cap stays hidden through the delay (a Sequence's OnStart fires before its delay) and pops in just
            // before it falls.
            m_Drop = DOTween.Sequence().OnComplete(m_OnDropDone);
            m_Drop.AppendInterval(delay);
            m_Drop.AppendCallback(m_OnDropStart);
            m_Drop.Append(self.DOLocalMoveY(m_RestPosition.y, fall).SetEase(Ease.InQuad));
            m_Drop.Append(self.DOScale(new Vector3(1f + m_LandSquash, 1f - m_LandSquash, 1f), impact).SetEase(Ease.OutQuad));
            m_Drop.Append(self.DOScale(Vector3.one, settle).SetEase(Ease.OutElastic, k_SettleOvershoot, k_SettlePeriod));
        }

        public void Hide()
        {
            KillDrop();
            if (m_Placed)
            {
                ResetPose();
            }

            gameObject.SetActive(false);
        }

        private void ResetPose()
        {
            transform.localPosition = m_RestPosition;
            transform.localScale = Vector3.one;
        }

        private void OnDropStart()
        {
            gameObject.SetActive(true);
        }

        private void ClearDrop()
        {
            m_Drop = null;
        }

        private void KillDrop()
        {
            if (m_Drop == null)
            {
                return;
            }

            m_Drop.Kill();
            m_Drop = null;
        }
    }
}
