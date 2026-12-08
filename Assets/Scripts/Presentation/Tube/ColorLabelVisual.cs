using DG.Tweening;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    // A tinted ribbon label. A dimmable label is darker until it glows (a halo sprite pulsing behind it).
    public sealed class ColorLabelVisual : MonoBehaviour, IPoolable
    {
        private const float k_DimmedBrightness = 0.6f;

        [SerializeField] private SpriteRenderer m_LabelRenderer;
        [SerializeField] private SpriteRenderer m_GlowRenderer;
        [SerializeField, Range(0f, 1f)] private float m_RibbonTopFraction = 0.75f;

        private Tween m_Pulse;
        private Vector3 m_GlowHomeScale = Vector3.one;
        private Color m_Tint = Color.white;
        private float m_Alpha = 1f;
        private float m_PulseScale = 1f;
        private float m_PulseDuration = 1f;
        private bool m_Glowing;
        private bool m_Dimmable;
        private bool m_GlowCached;

        private void OnDestroy()
        {
            KillPulse();
        }

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            ResetGlow();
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
            transform.localPosition = new Vector3(-bounds.center.x * scale, ribbonTopY - ribbonLocalY * scale, z);
        }

        public void SetPulse(float scale, float duration)
        {
            m_PulseScale = scale;
            m_PulseDuration = duration;
        }

        public void Show(Color tint, bool dimmable)
        {
            CacheGlow();
            ResetGlow();
            m_Tint = tint;
            m_Dimmable = dimmable;
            gameObject.SetActive(true);
            ApplyColors();
        }

        public void SetGlow(bool glowing)
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            CacheGlow();
            m_Glowing = glowing;
            ApplyColors();
            KillPulse();
            if (m_GlowRenderer == null)
            {
                return;
            }

            m_GlowRenderer.gameObject.SetActive(glowing);
            m_GlowRenderer.transform.localScale = m_GlowHomeScale;
            if (glowing)
            {
                m_Pulse = m_GlowRenderer.transform
                    .DOScale(m_GlowHomeScale * m_PulseScale, m_PulseDuration)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);
            }
        }

        public void SetAlpha(float alpha)
        {
            m_Alpha = alpha;
            ApplyColors();
        }

        private void ResetGlow()
        {
            KillPulse();
            m_Glowing = false;
            m_Alpha = 1f;
            if (m_GlowRenderer == null)
            {
                return;
            }

            if (m_GlowCached)
            {
                m_GlowRenderer.transform.localScale = m_GlowHomeScale;
            }

            m_GlowRenderer.gameObject.SetActive(false);
        }

        private void CacheGlow()
        {
            if (m_GlowCached || m_GlowRenderer == null)
            {
                return;
            }

            m_GlowHomeScale = m_GlowRenderer.transform.localScale;
            m_GlowCached = true;
        }

        private void ApplyColors()
        {
            Color labelColor = m_Tint;
            if (m_Dimmable && !m_Glowing)
            {
                labelColor.r *= k_DimmedBrightness;
                labelColor.g *= k_DimmedBrightness;
                labelColor.b *= k_DimmedBrightness;
            }

            labelColor.a = m_Alpha;
            if (m_LabelRenderer != null)
            {
                m_LabelRenderer.color = labelColor;
            }

            if (m_GlowRenderer != null)
            {
                Color glowColor = m_Tint;
                glowColor.a = m_Alpha;
                m_GlowRenderer.color = glowColor;
            }
        }

        private void KillPulse()
        {
            if (m_Pulse == null)
            {
                return;
            }

            m_Pulse.Kill();
            m_Pulse = null;
        }
    }
}
