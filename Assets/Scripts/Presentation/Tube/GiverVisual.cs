using GhostPalsSort.Presentation.Pooling;
using TMPro;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    // The giver arch sprite and its remaining-Pals counter on the top block.
    public sealed class GiverVisual : MonoBehaviour, IPoolable
    {
        [SerializeField] private TextMeshPro m_Counter;
        [SerializeField] private SpriteRenderer m_ArchRenderer;
        [SerializeField] private float m_CounterHeightFraction = 0.9f;
        [SerializeField] private float m_CounterFrontOffsetZ = 0.05f;

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            ShowCounter();
        }

        public void PlaceArch(float width, float backZ)
        {
            if (m_ArchRenderer == null || m_ArchRenderer.sprite == null)
            {
                return;
            }

            Vector2 spriteSize = m_ArchRenderer.sprite.bounds.size;
            float scale = spriteSize.x > 0f ? width / spriteSize.x : 1f;
            Transform arch = m_ArchRenderer.transform;
            arch.localScale = new Vector3(scale, scale, 1f);
            arch.localPosition = new Vector3(0f, 0f, backZ);
            float archHeight = spriteSize.y * scale;
            m_Counter.transform.localPosition = new Vector3(0f, archHeight * m_CounterHeightFraction, backZ - m_CounterFrontOffsetZ);
        }

        public void Activate()
        {
            ShowCounter();
            gameObject.SetActive(true);
        }

        public void SetRemaining(int remaining)
        {
            ShowCounter();
            m_Counter.SetText("{0}", remaining);
        }

        public void SetClosed()
        {
            m_Counter.gameObject.SetActive(false);
        }

        private void ShowCounter()
        {
            if (m_Counter == null)
            {
                return;
            }

            m_Counter.gameObject.SetActive(true);
        }
    }
}
