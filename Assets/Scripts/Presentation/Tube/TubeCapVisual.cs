using DG.Tweening;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    // The lid a locked glass tube gets. Until it is placed, Show and Play do nothing.
    public sealed class TubeCapVisual : MonoBehaviour, IPoolable
    {
        [SerializeField] private SpriteRenderer m_CapRenderer;

        private Tween m_Drop;
        private TweenCallback m_OnDropStart;
        private TweenCallback m_OnDropDone;
        private Vector3 m_RestPosition;
        private float m_DropHeight;
        private float m_DropDuration;
        private bool m_Placed;

        private void OnDestroy()
        {
            KillDrop();
        }

        public void Place(float rimTopLocalY, float width, float dropHeight, float dropDuration, float z)
        {
            KillDrop();
            m_RestPosition = new Vector3(0f, rimTopLocalY, z);
            m_DropHeight = dropHeight;
            m_DropDuration = dropDuration;
            m_Placed = true;
            transform.localPosition = m_RestPosition;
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
            transform.localPosition = m_RestPosition;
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
            transform.localPosition = m_RestPosition + new Vector3(0f, m_DropHeight, 0f);
            m_OnDropStart ??= OnDropStart;
            m_OnDropDone ??= ClearDrop;
            m_Drop = transform
                .DOLocalMoveY(m_RestPosition.y, m_DropDuration)
                .SetEase(Ease.OutBounce)
                .SetDelay(delay)
                .OnStart(m_OnDropStart)
                .OnComplete(m_OnDropDone);
        }

        public void Hide()
        {
            KillDrop();
            if (m_Placed)
            {
                transform.localPosition = m_RestPosition;
            }

            gameObject.SetActive(false);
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
