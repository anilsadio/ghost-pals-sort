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
        private float m_AirborneZ;
        private PalMaterialSets m_MaterialSets;
        private float m_IdlePauseMin;
        private float m_IdlePauseMax;

        // Idle plays one cycle, then holds its first frame for a random pause before the next cycle.
        private bool m_IdlePaused;
        private float m_IdleResumeTime;
        private int m_IdleCheckFrame;

        public int PalId { get; set; } = -1;
        public PalColor Color { get; private set; } = PalColor.None;
        public bool IsHidden { get; private set; }
        public bool IsSelected { get; private set; }
        public PalVisualState State { get; private set; } = PalVisualState.Idle;

        public Vector3 BaseScale => new Vector3(m_BaseScale, m_BaseScale, m_BaseScale);

        internal PalMotion Motion { get; set; }

        public void Configure(float idleSpeedMin, float idleSpeedMax, float baseScale, float airborneZ = 0f, PalMaterialSets materialSets = null,
            float idlePauseMin = 0f, float idlePauseMax = 0f)
        {
            m_MaterialSets = materialSets;
            m_IdlePauseMin = Mathf.Max(0f, idlePauseMin);
            m_IdlePauseMax = Mathf.Max(m_IdlePauseMin, idlePauseMax);
            m_AirborneZ = airborneZ;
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
                SetVisual(catalog.MysteryMesh, catalog.MysteryMaterial, GetMysterySet());
                return;
            }

            if (catalog.TryGet(color, out PalCatalog.ColorVisual visual))
            {
                SetVisual(visual.Mesh, visual.Material, GetSet(color, false));
            }
        }

        public void SetDimmed(bool dimmed)
        {
            if (m_Catalog == null || IsHidden || !m_Catalog.TryGet(Color, out PalCatalog.ColorVisual visual))
            {
                return;
            }

            bool useDimmed = dimmed && visual.DimmedMaterial != null;
            SetVisual(null, useDimmed ? visual.DimmedMaterial : visual.Material, GetSet(Color, useDimmed));
        }

        public void SetAirborne(bool airborne)
        {
            Vector3 position = transform.localPosition;
            transform.localPosition = new Vector3(position.x, position.y, airborne ? -m_AirborneZ : 0f);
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
            m_IdlePaused = false;
            if (m_Animator == null || !m_Animator.isActiveAndEnabled)
            {
                return;
            }

            m_Animator.Play(PalAnimatorHashes.For(state), 0, Random.value);
            m_Animator.speed = Random.Range(m_SpeedMin, m_SpeedMax);
            m_IdleCheckFrame = Time.frameCount + 1;
        }

        private void Update()
        {
            if (State != PalVisualState.Idle || m_IdlePauseMax <= 0f || m_Animator == null || !m_Animator.isActiveAndEnabled)
            {
                return;
            }

            if (m_IdlePaused)
            {
                if (Time.time >= m_IdleResumeTime)
                {
                    m_IdlePaused = false;
                    m_Animator.Play(PalAnimatorHashes.Idle, 0, 0f);
                    m_Animator.speed = Random.Range(m_SpeedMin, m_SpeedMax);
                    m_IdleCheckFrame = Time.frameCount + 1;
                }

                return;
            }

            // Play() takes effect on the next animator update, so the state read here is stale until then.
            if (Time.frameCount <= m_IdleCheckFrame)
            {
                return;
            }

            AnimatorStateInfo info = m_Animator.GetCurrentAnimatorStateInfo(0);
            if (info.shortNameHash != PalAnimatorHashes.Idle || info.normalizedTime < 1f)
            {
                return;
            }

            m_IdlePaused = true;
            m_IdleResumeTime = Time.time + Random.Range(m_IdlePauseMin, m_IdlePauseMax);
            m_Animator.Play(PalAnimatorHashes.Idle, 0, 0f);
            m_Animator.speed = 0f;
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
            m_IdlePaused = false;
        }

        public void OnDespawn()
        {
            if (Motion != null)
            {
                Motion.KillSilently();
            }

            SetSelected(false);
            PalId = -1;
            Color = PalColor.None;
            IsHidden = false;
        }

        private Renderer GetRenderer()
        {
            return m_SkinnedRenderer != null ? m_SkinnedRenderer : m_Renderer;
        }

        private Material[] GetSet(PalColor color, bool dimmed)
        {
            return m_SkinnedRenderer != null && m_MaterialSets != null ? m_MaterialSets.Get(color, dimmed) : null;
        }

        private Material[] GetMysterySet()
        {
            return m_SkinnedRenderer != null && m_MaterialSets != null ? m_MaterialSets.Mystery : null;
        }

        private void SetVisual(Mesh mesh, Material material, Material[] materialSet)
        {
            // The rigged model shares one mesh; only the MeshFilter path swaps meshes.
            if (mesh != null && m_SkinnedRenderer == null && m_MeshFilter != null)
            {
                m_MeshFilter.sharedMesh = mesh;
            }

            if (materialSet != null)
            {
                m_SkinnedRenderer.sharedMaterials = materialSet;
                return;
            }

            Renderer renderer = GetRenderer();
            if (material != null && renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }
    }
}
