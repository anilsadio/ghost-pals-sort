using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Pooling;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // A pooled ghost: animator state (with the asynchrony rule), selection layer, depth, scale, and a facade over
    // its look (PalLook: Hidden / Revealing / Revealed).
    public sealed class PalView : MonoBehaviour, IPoolable
    {
        private const float k_MinAnimatorSpeed = 0.01f;
        private const float k_MinStateLength = 0.05f;

        [SerializeField] private Animator m_Animator;
        [SerializeField] private SkinnedMeshRenderer m_SkinnedRenderer;

        private PalLook m_Look;
        private PalViewSettings m_Settings;

        public int PalId { get; internal set; } = -1;
        public PalColor PalColor => m_Look.PalColor;
        public bool IsHidden => m_Look.IsHidden;
        public Vector3 BaseScale => new Vector3(m_Settings.BaseScale, m_Settings.BaseScale, m_Settings.BaseScale);

        internal PalMotion Motion { get; set; }

        private void Awake()
        {
            m_Look = new PalLook(m_SkinnedRenderer);
        }

        private void OnDestroy()
        {
            m_Look.Clear();
        }

        public void OnSpawn()
        {
        }

        public void OnDespawn()
        {
            if (Motion != null)
            {
                Motion.KillSilently();
            }

            m_Look.Clear();
            SetSelected(false);
            PalId = -1;
        }

        public void Configure(in PalViewSettings settings)
        {
            m_Settings = settings;
            m_Look.Configure(settings.MaterialSets);
            ResetScale();
            SetSelected(false);
        }

        public void Apply(PalColor color, bool hidden)
        {
            m_Look.Show(color, hidden);
        }

        // True when the wipe started; false when the Pal was revealed at once (no clone free).
        public bool PlayRevealWipe(PalColor color, float duration, RevealMaterialPool pool)
        {
            return m_Look.PlayRevealWipe(color, duration, pool);
        }

        public void FastForwardWipe(float multiplier)
        {
            m_Look.FastForward(multiplier);
        }

        public void SetDimmed(bool dimmed)
        {
            m_Look.SetDimmed(dimmed);
        }

        // frontZ pulls an airborne Pal further toward the camera (a flying Pal passes in front of hovering ones).
        public void SetAirborne(bool airborne, float frontZ = 0f)
        {
            Vector3 position = transform.localPosition;
            transform.localPosition = new Vector3(position.x, position.y, airborne ? -(m_Settings.AirborneZ + frontZ) : 0f);
        }

        public void SetSelected(bool selected)
        {
            int layer = selected ? m_Settings.SelectedPalLayer : m_Settings.PalLayer;
            if (layer < 0)
            {
                return;
            }

            gameObject.layer = layer;
            m_SkinnedRenderer.gameObject.layer = layer;
        }

        public void PlayState(PalVisualState state)
        {
            if (!m_Animator.isActiveAndEnabled)
            {
                return;
            }

            float animSpeed = m_Settings.IdleSpeed.Random();
            m_Animator.speed = animSpeed;
            int hash = PalAnimatorHashes.For(state);
            if (state == PalVisualState.Idle)
            {
                hash = PickIdle(animSpeed);
            }

            // Blend from the current pose (a short cross-fade), starting the new state at a random point.
            float blend = m_Settings.StateBlendSeconds;
            if (blend <= 0f)
            {
                m_Animator.Play(hash, 0, Random.value);
                return;
            }

            float currentLength = m_Animator.GetCurrentAnimatorStateInfo(0).length;
            m_Animator.CrossFade(hash, blend / Mathf.Max(k_MinStateLength, currentLength), 0, Random.value);
        }

        public void ResetScale()
        {
            transform.localScale = BaseScale;
        }

        // The Animator holds the rest (Idle -> IdleRest -> Idle); divide out the animator speed so the hold lasts real seconds.
        private int PickIdle(float animSpeed)
        {
            float restMin = m_Settings.IdleRest.Min;
            float restMax = m_Settings.IdleRest.Max;
            float restSpeed = IdleRestTiming.RestSpeed(restMin, restMax, Random.value) / Mathf.Max(k_MinAnimatorSpeed, animSpeed);
            m_Animator.SetFloat(PalAnimatorHashes.RestSpeed, restSpeed);
            bool rests = Random.value < IdleRestTiming.RestShare(restMin, restMax, m_Settings.IdleCycleSeconds);
            return rests ? PalAnimatorHashes.IdleRest : PalAnimatorHashes.Idle;
        }
    }
}
