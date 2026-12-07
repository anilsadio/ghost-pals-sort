using TMPro;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    public sealed class GiverVisual : MonoBehaviour
    {
        [SerializeField] private TextMeshPro m_Counter;
        [SerializeField] private SpriteRenderer m_ArchRenderer;
        [SerializeField] private float m_CounterHeightFraction = 0.9f;
        [SerializeField] private float m_CounterFrontOffsetZ = 0.05f;
        [SerializeField] private float m_StepOutDepthZ = 0.1f;

        private float m_BackZ;

        public void PlaceArch(float width, float backZ)
        {
            m_BackZ = backZ;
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

        public Vector3 GetSpawnLocalPosition(Vector3 slotLocalPosition)
        {
            return new Vector3(slotLocalPosition.x, slotLocalPosition.y, m_BackZ + m_StepOutDepthZ);
        }

        public void Activate()
        {
            ResetState();
            gameObject.SetActive(true);
        }

        public void SetRemaining(int remaining)
        {
            m_Counter.gameObject.SetActive(true);
            m_Counter.SetText("{0}", remaining);
        }

        public void SetClosed()
        {
            m_Counter.gameObject.SetActive(false);
        }

        public void ResetState()
        {
            m_Counter.gameObject.SetActive(true);
        }

        public void Hide()
        {
            ResetState();
            gameObject.SetActive(false);
        }
    }
}
