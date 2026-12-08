using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    // A color label, still: each color has its own sprite (the eyes differ), drawn untinted. The old glow halo child stays in the prefab but is always hidden.
    public sealed class ColorLabelVisual : MonoBehaviour, IPoolable
    {
        [SerializeField] private SpriteRenderer m_LabelRenderer;
        [SerializeField] private SpriteRenderer m_GlowRenderer;
        [SerializeField, Range(0f, 1f)] private float m_RibbonTopFraction = 0.75f;
        [Tooltip("Horizontal center of the ribbon as a fraction of the sprite width; the label is centered on it.")]
        [SerializeField, Range(0f, 1f)] private float m_RibbonCenterXFraction = 0.52f;

        private float m_Alpha = 1f;

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
        }

        public void Place(float width, float ribbonTopY, float z)
        {
            if (m_LabelRenderer == null || m_LabelRenderer.sprite == null)
            {
                transform.localPosition = new Vector3(0f, ribbonTopY, z);
                return;
            }

            Bounds bounds = m_LabelRenderer.sprite.bounds;
            float scale = bounds.size.x > 0f ? width / bounds.size.x : 1f;
            float ribbonLocalY = bounds.min.y + m_RibbonTopFraction * bounds.size.y;
            transform.localScale = new Vector3(scale, scale, 1f);
            float ribbonCenterX = bounds.min.x + m_RibbonCenterXFraction * bounds.size.x;
            transform.localPosition = new Vector3(-ribbonCenterX * scale, ribbonTopY - ribbonLocalY * scale, z);
        }

        public void Show(Sprite label)
        {
            if (m_LabelRenderer != null && label != null)
            {
                m_LabelRenderer.sprite = label;
            }

            m_Alpha = 1f;
            if (m_GlowRenderer != null)
            {
                m_GlowRenderer.gameObject.SetActive(false);
            }

            gameObject.SetActive(true);
            ApplyColor();
        }

        public void SetAlpha(float alpha)
        {
            m_Alpha = alpha;
            ApplyColor();
        }

        private void ApplyColor()
        {
            if (m_LabelRenderer == null)
            {
                return;
            }

            m_LabelRenderer.color = new Color(1f, 1f, 1f, m_Alpha);
        }
    }
}
