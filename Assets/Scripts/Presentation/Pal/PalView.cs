using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    public sealed class PalView : MonoBehaviour, IPoolable
    {
        private const int k_Unresolved = -2;

        private static int s_PalLayer = k_Unresolved;
        private static int s_SelectedPalLayer = k_Unresolved;

        [SerializeField] private Animator m_Animator;
        [SerializeField] private Renderer m_Renderer;
        [SerializeField] private MeshFilter m_MeshFilter;
        [SerializeField] private SkinnedMeshRenderer m_SkinnedRenderer;
        [SerializeField] private GameObject m_MysteryVisual;

        private PalCatalog m_Catalog;
        private float m_SpeedMin = 1f;
        private float m_SpeedMax = 1f;
        private float m_BaseScale = 1f;

        public int PalId { get; set; } = -1;
        public PalColor Color { get; private set; } = PalColor.None;
        public bool IsHidden { get; private set; }
        public bool IsSelected { get; private set; }
        public PalVisualState State { get; private set; } = PalVisualState.Idle;

        public Vector3 BaseScale => new Vector3(m_BaseScale, m_BaseScale, m_BaseScale);

        internal PalMotion Motion { get; set; }

        public void Configure(float idleSpeedMin, float idleSpeedMax, float baseScale)
        {
            m_SpeedMin = idleSpeedMin;
            m_SpeedMax = idleSpeedMax;
            m_BaseScale = baseScale;
            ResetScale();
        }

        public void Apply(PalColor color, bool hidden, PalCatalog catalog)
        {
            m_Catalog = catalog;
            Color = color;
            IsHidden = hidden;
            if (m_MysteryVisual != null)
            {
                m_MysteryVisual.SetActive(hidden);
            }

            if (hidden)
            {
                SetVisual(catalog.MysteryMesh, catalog.MysteryMaterial);
                return;
            }

            if (catalog.TryGet(color, out PalCatalog.ColorVisual visual))
            {
                SetVisual(visual.Mesh, visual.Material);
            }
        }

        public void SetDimmed(bool dimmed)
        {
            if (m_Catalog == null || IsHidden || !m_Catalog.TryGet(Color, out PalCatalog.ColorVisual visual))
            {
                return;
            }

            Material material = dimmed && visual.DimmedMaterial != null ? visual.DimmedMaterial : visual.Material;
            SetVisual(null, material);
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (s_PalLayer == k_Unresolved)
            {
                s_PalLayer = LayerMask.NameToLayer("Pal");
                s_SelectedPalLayer = LayerMask.NameToLayer("SelectedPal");
            }

            int layer = selected ? s_SelectedPalLayer : s_PalLayer;
            if (layer < 0)
            {
                return;
            }

            gameObject.layer = layer;
            Renderer renderer = GetRenderer();
            if (renderer != null)
            {
                renderer.gameObject.layer = layer;
            }
        }

        public void PlayState(PalVisualState state)
        {
            State = state;
            if (m_Animator == null || !m_Animator.isActiveAndEnabled)
            {
                return;
            }

            m_Animator.Play(PalAnimatorHashes.For(state), 0, Random.value);
            m_Animator.speed = Random.Range(m_SpeedMin, m_SpeedMax);
        }

        public void ResetScale()
        {
            transform.localScale = new Vector3(m_BaseScale, m_BaseScale, m_BaseScale);
        }

        public void OnSpawn()
        {
            ResetScale();
            SetSelected(false);
            State = PalVisualState.Idle;
        }

        public void OnDespawn()
        {
            if (Motion != null)
            {
                Motion.KillSilently();
            }

            PalId = -1;
            Color = PalColor.None;
            IsHidden = false;
            IsSelected = false;
        }

        private Renderer GetRenderer()
        {
            return m_SkinnedRenderer != null ? m_SkinnedRenderer : m_Renderer;
        }

        private void SetVisual(Mesh mesh, Material material)
        {
            if (mesh != null)
            {
                if (m_SkinnedRenderer != null)
                {
                    m_SkinnedRenderer.sharedMesh = mesh;
                }
                else if (m_MeshFilter != null)
                {
                    m_MeshFilter.sharedMesh = mesh;
                }
            }

            Renderer renderer = GetRenderer();
            if (material != null && renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
