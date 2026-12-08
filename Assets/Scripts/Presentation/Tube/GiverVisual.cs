using GhostPalsSort.Presentation.Layout;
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
        [Tooltip("Center of the top plate (the counter's tablet) below the arch top, as a fraction of one slot's arch height. PalGiver.png: plate y 165-580 of 1530 px.")]
        [SerializeField, Range(0f, 1f)] private float m_PlateCenterFromTop = 0.243f;
        [Tooltip("Plate width as a fraction of the giver width (PalGiver.png: x 255-800 of 1052 px).")]
        [SerializeField, Range(0f, 1f)] private float m_PlateWidthFraction = 0.518f;
        [Tooltip("Plate height as a fraction of one slot's arch height (415 of 1530 px).")]
        [SerializeField, Range(0f, 1f)] private float m_PlateHeightFraction = 0.271f;
        [Tooltip("The counter's box fills this much of the plate; the text auto-sizes inside it.")]
        [SerializeField, Range(0.1f, 1f)] private float m_CounterFill = 0.8f;
        [SerializeField] private float m_CounterFrontOffsetZ = 0.05f;

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            ShowCounter();
        }

        // The arch sprite is 9-sliced (pillars stretch only): scaled uniformly to the width, its sliced size makes it
        // `height` tall in world units.
        public void PlaceArch(float width, float height, float backZ)
        {
            if (m_ArchRenderer == null || m_ArchRenderer.sprite == null)
            {
                return;
            }

            Vector2 spriteSize = m_ArchRenderer.sprite.bounds.size;
            float scale = spriteSize.x > 0f ? width / spriteSize.x : 1f;
            m_ArchRenderer.drawMode = SpriteDrawMode.Sliced;
            m_ArchRenderer.size = new Vector2(spriteSize.x, height / scale);
            Transform arch = m_ArchRenderer.transform;
            arch.localScale = new Vector3(scale, scale, 1f);
            arch.localPosition = new Vector3(0f, 0f, backZ);
            // The top block keeps its size however tall the arch grows: hang the counter from the top, sized to the plate.
            float oneSlotHeight = width * BoardLayout.k_GiverAspect;
            float counterY = height - oneSlotHeight * m_PlateCenterFromTop;
            m_Counter.transform.localPosition = new Vector3(0f, counterY, backZ - m_CounterFrontOffsetZ);
            m_Counter.rectTransform.sizeDelta = new Vector2(
                width * m_PlateWidthFraction * m_CounterFill,
                oneSlotHeight * m_PlateHeightFraction * m_CounterFill);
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
