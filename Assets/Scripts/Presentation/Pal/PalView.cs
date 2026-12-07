using System;
using DG.Tweening;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    public sealed class PalView : MonoBehaviour, IPoolable
    {
        private const int k_Unresolved = -2;
        private const float k_IdleCycleSeconds = 0.96f;

        private static int s_PalLayer = k_Unresolved;
        private static int s_SelectedPalLayer = k_Unresolved;
        private static readonly int s_BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int s_QuestionIntensityId = Shader.PropertyToID("_QuestionIntensity");

        [SerializeField] private Animator m_Animator;
        [SerializeField] private Renderer m_Renderer;
        [SerializeField] private MeshFilter m_MeshFilter;
        [SerializeField] private SkinnedMeshRenderer m_SkinnedRenderer;
        [SerializeField] private GameObject m_MysteryVisual;

        private PalCatalog m_Catalog;
        private float m_SpeedMin = 1f;
        private float m_SpeedMax = 1f;
        private float m_RestMin;
        private float m_RestMax;
        private float m_BaseScale = 1f;
        private float m_AirborneZ;
        private PalMaterialSets m_MaterialSets;
        private Tween m_Wipe;
        private Material m_WipeClone;
        private Action<Material> m_WipeRelease;
        private Material[] m_WipeSet;
        private TweenCallback m_OnWipeDone;

        public int PalId { get; set; } = -1;
        public PalColor Color { get; private set; } = PalColor.None;
        public bool IsHidden { get; private set; }
        public bool IsSelected { get; private set; }
        public PalVisualState State { get; private set; } = PalVisualState.Idle;

        public Vector3 BaseScale => new Vector3(m_BaseScale, m_BaseScale, m_BaseScale);

        internal PalMotion Motion { get; set; }

        public void Configure(float idleSpeedMin, float idleSpeedMax, float baseScale, float airborneZ = 0f, PalMaterialSets materialSets = null)
        {
            m_MaterialSets = materialSets;
            m_AirborneZ = airborneZ;
            m_SpeedMin = idleSpeedMin;
            m_SpeedMax = idleSpeedMax;
            m_BaseScale = baseScale;
            ResetScale();
        }

        public void Configure(float idleSpeedMin, float idleSpeedMax, float baseScale, float airborneZ, PalMaterialSets materialSets, float restMin, float restMax)
        {
            m_RestMin = restMin;
            m_RestMax = restMax;
            Configure(idleSpeedMin, idleSpeedMax, baseScale, airborneZ, materialSets);
        }

        public void Apply(PalColor color, bool hidden, PalCatalog catalog)
        {
            FinishWipe();
            m_Catalog = catalog;
            Color = color;
            IsHidden = hidden;
            if (m_MysteryVisual != null)
            {
                m_MysteryVisual.SetActive(hidden);
            }

            if (hidden)
            {
                SetVisual(catalog.MysteryMesh, catalog.MysteryLook, GetMysterySet());
                return;
            }

            if (catalog.TryGet(color, out PalCatalog.ColorVisual visual))
            {
                SetVisual(visual.Mesh, visual.Material, GetSet(color, false));
            }
        }

        public bool PlayRevealWipe(PalColor color, Material clone, Color tint, float duration, Action<Material> release)
        {
            if (clone == null || m_SkinnedRenderer == null || m_Catalog == null || !m_Catalog.TryGet(color, out _))
            {
                return false;
            }

            FinishWipe();
            Color = color;
            IsHidden = false;
            if (m_MysteryVisual != null)
            {
                m_MysteryVisual.SetActive(false);
            }

            clone.SetColor(s_BaseColorId, tint);
            clone.SetFloat(s_QuestionIntensityId, 1f);
            m_WipeSet ??= new Material[2];
            m_WipeSet[0] = clone;
            m_WipeSet[1] = clone;
            m_SkinnedRenderer.sharedMaterials = m_WipeSet;
            m_WipeClone = clone;
            m_WipeRelease = release;
            m_OnWipeDone ??= FinishWipe;
            m_Wipe = clone.DOFloat(0f, s_QuestionIntensityId, duration)
                .SetEase(Ease.InOutSine)
                .OnComplete(m_OnWipeDone);
            return true;
        }

        public void FastForwardWipe(float multiplier)
        {
            if (m_Wipe != null && m_Wipe.IsActive())
            {
                m_Wipe.timeScale = multiplier;
            }
        }

        public void SetDimmed(bool dimmed)
        {
            FinishWipe();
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
            if (m_Animator == null || !m_Animator.isActiveAndEnabled)
            {
                return;
            }

            float animSpeed = UnityEngine.Random.Range(m_SpeedMin, m_SpeedMax);
            m_Animator.speed = animSpeed;
            int hash = PalAnimatorHashes.For(state);
            if (state == PalVisualState.Idle)
            {
                // The Animator holds the rest (Idle -> IdleRest -> Idle); divide out the animator speed so the hold lasts real seconds.
                m_Animator.SetFloat(PalAnimatorHashes.RestSpeed, IdleRestTiming.RestSpeed(m_RestMin, m_RestMax, UnityEngine.Random.value) / Mathf.Max(0.01f, animSpeed));
                if (UnityEngine.Random.value < IdleRestTiming.RestShare(m_RestMin, m_RestMax, k_IdleCycleSeconds))
                {
                    hash = PalAnimatorHashes.IdleRest;
                }
            }

            m_Animator.Play(hash, 0, UnityEngine.Random.value);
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

            FinishWipe();
            SetSelected(false);
            PalId = -1;
            Color = PalColor.None;
            IsHidden = false;
        }

        private void OnDestroy()
        {
            if (m_Wipe != null && m_Wipe.IsActive())
            {
                m_Wipe.Kill();
            }

            m_Wipe = null;
        }

        private void FinishWipe()
        {
            if (m_WipeClone == null)
            {
                return;
            }

            Tween wipe = m_Wipe;
            m_Wipe = null;
            if (wipe != null && wipe.IsActive())
            {
                wipe.Kill();
            }

            Material clone = m_WipeClone;
            Action<Material> release = m_WipeRelease;
            m_WipeClone = null;
            m_WipeRelease = null;
            if (m_Catalog != null && m_Catalog.TryGet(Color, out PalCatalog.ColorVisual visual))
            {
                SetVisual(visual.Mesh, visual.Material, GetSet(Color, false));
            }

            release?.Invoke(clone);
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
