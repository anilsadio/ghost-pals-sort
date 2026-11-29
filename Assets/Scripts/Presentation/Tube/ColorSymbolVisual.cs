using DG.Tweening;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using UnityEngine;

namespace GhostPalsSort.Presentation.Tube
{
    public sealed class ColorSymbolVisual : MonoBehaviour
    {
        private const float k_DimmedAlpha = 0.4f;

        [SerializeField] private SpriteRenderer m_SymbolRenderer;
        [SerializeField] private Renderer m_TintRenderer;
        [SerializeField] private float m_GlowScale = 1.15f;
        [SerializeField] private float m_GlowPulseDuration = 0.5f;

        private Transform m_PulseTarget;
        private Vector3 m_HomeScale = Vector3.one;
        private Tween m_Pulse;
        private Color m_Tint = Color.white;
        private bool m_HomeCached;
        private bool m_Glowing;

        public void Configure(PalColor bound, PalCatalog catalog)
        {
            CacheHome();
            ResetState();
            if (bound == PalColor.None || catalog == null || !catalog.TryGet(bound, out PalCatalog.ColorVisual visual))
            {
                gameObject.SetActive(false);
                return;
            }

            gameObject.SetActive(true);
            m_Tint = visual.DisplayTint;
            if (m_SymbolRenderer != null)
            {
                m_SymbolRenderer.sprite = visual.Symbol;
            }

            if (m_TintRenderer != null && visual.ColorTubeMaterial != null)
            {
                m_TintRenderer.sharedMaterial = visual.ColorTubeMaterial;
            }

            ApplyTint(false);
        }

        public void SetGlow(bool glowing)
        {
            if (glowing == m_Glowing || !gameObject.activeSelf)
            {
                return;
            }

            CacheHome();
            m_Glowing = glowing;
            ApplyTint(glowing);
            KillPulse();
            m_PulseTarget.localScale = m_HomeScale;
            if (glowing)
            {
                m_Pulse = m_PulseTarget
                    .DOScale(m_HomeScale * m_GlowScale, m_GlowPulseDuration)
                    .SetEase(Ease.InOutSine)
                    .SetLoops(-1, LoopType.Yoyo);
            }
        }

        public void ResetState()
        {
            KillPulse();
            m_Glowing = false;
            if (m_HomeCached)
            {
                m_PulseTarget.localScale = m_HomeScale;
            }
        }

        private void OnDestroy()
        {
            KillPulse();
        }

        private void CacheHome()
        {
            if (m_HomeCached)
            {
                return;
            }

            m_PulseTarget = m_SymbolRenderer != null ? m_SymbolRenderer.transform : transform;
            m_HomeScale = m_PulseTarget.localScale;
            m_HomeCached = true;
        }

        private void ApplyTint(bool glowing)
        {
            if (m_SymbolRenderer == null)
            {
                return;
            }

            Color tint = m_Tint;
            tint.a = glowing ? 1f : k_DimmedAlpha;
            m_SymbolRenderer.color = tint;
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
