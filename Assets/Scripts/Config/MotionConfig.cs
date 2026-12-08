using UnityEngine;
using UnityEngine.Serialization;

namespace GhostPalsSort.Config
{
    // Timing and distances of everything that moves: Pals, covers, caps, labels.
    [CreateAssetMenu(menuName = "GhostPalsSort/MotionConfig", fileName = "MotionConfig")]
    public sealed class MotionConfig : ScriptableObject
    {
        [Header("Lift and travel")]
        [Tooltip("How far a selected Pal rises from its slot (it stays inside the tube).")]
        [SerializeField, Min(0f)] private float m_SelectLift = 0.3f;
        [Tooltip("Seconds a Pal takes to rise when selected.")]
        [SerializeField, Min(0f)] private float m_LiftDuration = 0.15f;
        [Tooltip("Seconds a giver Pal takes to step out of its arch.")]
        [FormerlySerializedAs("m_TravelDuration")]
        [SerializeField, Min(0f)] private float m_StepOutDuration = 0.42f;
        [Tooltip("Board units per second along the arc when a Pal travels between tubes (far moves take longer).")]
        [SerializeField, Min(0.01f)] private float m_TravelSpeed = 9f;
        [Tooltip("Shortest and longest seconds a tube-to-tube travel may take, whatever its length.")]
        [SerializeField, Min(0f)] private float m_TravelMinDuration = 0.4f;
        [SerializeField, Min(0f)] private float m_TravelMaxDuration = 0.85f;
        [Tooltip("Seconds a lifted Pal takes to drop back into its slot.")]
        [SerializeField, Min(0f)] private float m_ReturnDuration = 0.18f;
        [Tooltip("Seconds between the Pals of one moved group.")]
        [SerializeField, Min(0f)] private float m_StaggerDelay = 0.05f;
        [Tooltip("Time scale applied to running Pal tweens when a new command arrives.")]
        [SerializeField, Min(1f)] private float m_FastForwardMultiplier = 3f;

        [Header("Travel arc")]
        [Tooltip("Height of the arc's peak above the higher of the two rims.")]
        [SerializeField, Min(0f)] private float m_ArcRimClearance = 0.45f;
        [Tooltip("Extra arc height per board unit between the source and target tubes (far moves arc higher).")]
        [SerializeField, Min(0f)] private float m_ArcHeightPerUnit = 0.12f;
        [Tooltip("How far above a rim a Pal climbs straight out of its tube, and starts its straight drop into the target, before it moves sideways (about the Pal's half height, so its body clears the walls).")]
        [SerializeField, Min(0f)] private float m_ArcMouthClearance = 0.35f;
        [Tooltip("How far below the top of the play area (under the top HUD) a flight arc peaks at most, in board units (about the swollen Pal's upper half).")]
        [SerializeField, Min(0f)] private float m_ArcCeilingMargin = 0.4f;
        [Tooltip("Extra board-local depth toward the camera, on top of the airborne depth, while a Pal flies its arc.")]
        [SerializeField, Min(0f)] private float m_ArcFrontZ = 0.3f;
        [Tooltip("Scale (multiple of base) a traveling Pal swells to by the middle of its flight.")]
        [SerializeField, Min(1f)] private float m_TravelPeakScale = 1.18f;
        [Tooltip("Seconds a dust trail lingers after its Pal lands, before it returns to the pool.")]
        [SerializeField, Min(0f)] private float m_TrailLinger = 0.55f;

        [Header("Landing")]
        [Tooltip("How much a landing Pal squashes (fraction of its height).")]
        [SerializeField, Min(0f)] private float m_LandSquash = 0.15f;
        [Tooltip("Seconds of each half of the landing squash (squash, then back to base scale).")]
        [SerializeField, Min(0f)] private float m_LandSquashDuration = 0.07f;
        [Tooltip("Scale (fraction of base) a giver Pal starts at when it steps out of the arch.")]
        [SerializeField, Range(0.05f, 1f)] private float m_StepOutStartScale = 0.6f;

        [Header("Completion")]
        [Tooltip("Seconds between the Pals of a tube that just locked.")]
        [SerializeField, Min(0f)] private float m_CompletionStagger = 0.08f;
        [Tooltip("How far a locked Pal sinks into its tube.")]
        [SerializeField, Min(0f)] private float m_LockedSinkDepth = 0.15f;
        [Tooltip("Seconds a locking Pal takes to sink by LockedSinkDepth.")]
        [SerializeField, Min(0f)] private float m_SinkDuration = 0.25f;
        [Tooltip("Seconds a locking Pal plays Sleep before it sinks.")]
        [SerializeField, Min(0f)] private float m_SleepLeadIn = 0.3f;

        [Header("Mystery reveal")]
        [Tooltip("Seconds the revealed Pal's scale punch takes.")]
        [SerializeField, Min(0f)] private float m_RevealDuration = 0.3f;
        [Tooltip("Scale punch on reveal, as a share of the Pal's base scale (0 = none). Position is untouched.")]
        [SerializeField, Range(0f, 0.5f)] private float m_RevealPunch = 0.12f;
        [Tooltip("Seconds the Mystery question marks take to wipe away.")]
        [SerializeField, Min(0f)] private float m_RevealWipeDuration = 0.45f;

        [Header("Idle")]
        [Tooltip("Animator speed range picked per Pal and per state change, so no two Pals stay in sync.")]
        [SerializeField] private FloatRange m_IdleSpeed = new FloatRange(0.85f, 1.15f);
        [Tooltip("Seconds an idle Pal holds its rest pose; the range is picked per Pal.")]
        [SerializeField] private FloatRange m_IdleRest = new FloatRange(3f, 5f);
        [Tooltip("Length in seconds of one Idle clip cycle at speed 1 (used to share time between Idle and IdleRest).")]
        [SerializeField, Min(0.01f)] private float m_IdleCycleSeconds = 0.96f;

        [Tooltip("Seconds a Pal's animation blends into the next state (idle, land, sleep...) instead of snapping.")]
        [SerializeField, Min(0f)] private float m_StateBlendSeconds = 0.15f;

        [Header("Tube parts")]
        [Tooltip("Seconds the cover cloth takes to rise and fade.")]
        [SerializeField, Min(0f)] private float m_CoverLiftDuration = 0.4f;
        [Tooltip("Seconds the lock cap takes to drop onto the rim.")]
        [SerializeField, Min(0f)] private float m_CapDropDuration = 0.45f;
        [Tooltip("How much the cap squashes as it lands (it falls stretched by half of this).")]
        [SerializeField, Range(0f, 0.5f)] private float m_CapLandSquash = 0.25f;
        [Tooltip("How much a tube and the Pals in it squash when its cap lands (0 = none).")]
        [SerializeField, Range(0f, 0.3f)] private float m_TubeSquish = 0.06f;
        [Tooltip("Seconds the tube squish takes, squash and spring back.")]
        [SerializeField, Min(0f)] private float m_TubeSquishDuration = 0.45f;

        public float SelectLift => m_SelectLift;
        public float LiftDuration => m_LiftDuration;
        public float StepOutDuration => m_StepOutDuration;
        public float TravelSpeed => m_TravelSpeed;
        public float TravelMinDuration => m_TravelMinDuration;
        public float TravelMaxDuration => Mathf.Max(m_TravelMinDuration, m_TravelMaxDuration);
        public float ReturnDuration => m_ReturnDuration;
        public float StaggerDelay => m_StaggerDelay;
        public float FastForwardMultiplier => m_FastForwardMultiplier;
        public float ArcRimClearance => m_ArcRimClearance;
        public float ArcHeightPerUnit => m_ArcHeightPerUnit;
        public float ArcMouthClearance => m_ArcMouthClearance;
        public float ArcCeilingMargin => m_ArcCeilingMargin;
        public float ArcFrontZ => m_ArcFrontZ;
        public float TravelPeakScale => m_TravelPeakScale;
        public float TrailLinger => m_TrailLinger;
        public float LandSquash => m_LandSquash;
        public float LandSquashDuration => m_LandSquashDuration;
        public float StepOutStartScale => m_StepOutStartScale;
        public float CompletionStagger => m_CompletionStagger;
        public float LockedSinkDepth => m_LockedSinkDepth;
        public float SinkDuration => m_SinkDuration;
        public float SleepLeadIn => m_SleepLeadIn;
        public float RevealDuration => m_RevealDuration;
        public float RevealWipeDuration => m_RevealWipeDuration;
        public float RevealPunch => m_RevealPunch;
        public FloatRange IdleSpeed => m_IdleSpeed;
        public FloatRange IdleRest => m_IdleRest;
        public float IdleCycleSeconds => m_IdleCycleSeconds;
        public float StateBlendSeconds => m_StateBlendSeconds;
        public float CoverLiftDuration => m_CoverLiftDuration;
        public float CapDropDuration => m_CapDropDuration;
        public float CapLandSquash => m_CapLandSquash;
        public float TubeSquish => m_TubeSquish;
        public float TubeSquishDuration => m_TubeSquishDuration;

        private void OnValidate()
        {
            m_IdleSpeed = m_IdleSpeed.Clamped(0.01f);
            m_IdleRest = m_IdleRest.Clamped(0f);
        }
    }
}
