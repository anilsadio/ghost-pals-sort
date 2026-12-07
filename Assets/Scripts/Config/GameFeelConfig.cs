using UnityEngine;

namespace GhostPalsSort.Config
{
    [CreateAssetMenu(menuName = "GhostPalsSort/GameFeelConfig", fileName = "GameFeelConfig")]
    public sealed class GameFeelConfig : ScriptableObject
    {
        [SerializeField, Min(0f)] private float m_StaggerDelay = 0.05f;
        [SerializeField, Min(0f)] private float m_LiftHeight = 0.6f;
        [Tooltip("How far a selected Pal rises from its slot (it stays inside the tube).")]
        [SerializeField, Min(0f)] private float m_SelectLift = 0.3f;
        [Tooltip("Height above the higher rim that a traveling Pal clears before it drops into the target.")]
        [SerializeField, Min(0f)] private float m_TravelClearance = 0.25f;
        [SerializeField, Min(0f)] private float m_LiftDuration = 0.15f;
        [SerializeField, Min(0f)] private float m_TravelDuration = 0.28f;
        [SerializeField, Min(0f)] private float m_LandSquash = 0.15f;
        [SerializeField, Min(0f)] private float m_ReturnDuration = 0.18f;
        [SerializeField, Min(1f)] private float m_FastForwardMultiplier = 3f;
        [SerializeField, Min(0.01f)] private float m_IdleSpeedMin = 0.85f;
        [SerializeField, Min(0.01f)] private float m_IdleSpeedMax = 1.15f;
        [SerializeField, Min(0f)] private float m_IdleRestMin = 3f;
        [SerializeField, Min(0f)] private float m_IdleRestMax = 5f;
        [SerializeField, Min(0f)] private float m_FailGraceSeconds = 2f;
        [SerializeField, Min(0f)] private float m_CompletionStagger = 0.08f;
        [SerializeField, Min(0f)] private float m_LockedSinkDepth = 0.15f;
        [SerializeField, Min(0f)] private float m_RevealDuration = 0.3f;
        [SerializeField, Range(0.05f, 0.4f)] private float m_RefitDuration = 0.35f;
        [SerializeField, Min(0f)] private float m_PopupDelay = 0.3f;
        [SerializeField, Min(0f)] private float m_TouchMargin = 0.15f;

        [Tooltip("Seconds the Mystery question marks take to wipe away.")]
        [SerializeField, Min(0f)] private float m_RevealWipeDuration = 0.45f;
        [Tooltip("Pooled Pal_Hidden clones for simultaneous reveal wipes.")]
        [SerializeField, Min(0)] private int m_RevealPoolSize = 8;

        [Header("Pal motion details")]
        [Tooltip("Seconds of each half of the landing squash (squash, then back to base scale).")]
        [SerializeField, Min(0f)] private float m_LandSquashDuration = 0.07f;
        [Tooltip("Seconds a locking Pal plays Sleep before it sinks.")]
        [SerializeField, Min(0f)] private float m_SleepLeadIn = 0.3f;
        [Tooltip("Seconds a locking Pal takes to sink by LockedSinkDepth.")]
        [SerializeField, Min(0f)] private float m_SinkDuration = 0.25f;
        [Tooltip("Scale (fraction of base) a giver Pal starts at when it steps out of the arch.")]
        [SerializeField, Range(0.05f, 1f)] private float m_StepOutStartScale = 0.6f;
        [Tooltip("Length in seconds of one Idle clip cycle at speed 1 (used to share time between Idle and IdleRest).")]
        [SerializeField, Min(0.01f)] private float m_IdleCycleSeconds = 0.96f;

        [Header("Tube parts")]
        [Tooltip("Seconds the cover cloth takes to rise and fade.")]
        [SerializeField, Min(0f)] private float m_CoverLiftDuration = 0.4f;
        [Tooltip("Seconds the lock cap takes to drop onto the rim.")]
        [SerializeField, Min(0f)] private float m_CapDropDuration = 0.45f;
        [Tooltip("Peak scale of the color label glow pulse (multiple of its home scale).")]
        [SerializeField, Min(1f)] private float m_LabelGlowScale = 1.1f;
        [Tooltip("Seconds of one half of the color label glow pulse.")]
        [SerializeField, Min(0.01f)] private float m_LabelGlowPulseDuration = 0.5f;

        public float LandSquashDuration => m_LandSquashDuration;
        public float SleepLeadIn => m_SleepLeadIn;
        public float SinkDuration => m_SinkDuration;
        public float StepOutStartScale => m_StepOutStartScale;
        public float IdleCycleSeconds => m_IdleCycleSeconds;
        public float CoverLiftDuration => m_CoverLiftDuration;
        public float CapDropDuration => m_CapDropDuration;
        public float LabelGlowScale => m_LabelGlowScale;
        public float LabelGlowPulseDuration => m_LabelGlowPulseDuration;

        public float RevealWipeDuration => m_RevealWipeDuration;
        public int RevealPoolSize => m_RevealPoolSize;
        public float StaggerDelay => m_StaggerDelay;
        public float LiftHeight => m_LiftHeight;
        public float SelectLift => m_SelectLift;
        public float TravelClearance => m_TravelClearance;
        public float LiftDuration => m_LiftDuration;
        public float TravelDuration => m_TravelDuration;
        public float LandSquash => m_LandSquash;
        public float ReturnDuration => m_ReturnDuration;
        public float FastForwardMultiplier => m_FastForwardMultiplier;
        public float IdleSpeedMin => m_IdleSpeedMin;
        public float IdleSpeedMax => m_IdleSpeedMax;
        public float IdleRestMin => m_IdleRestMin;
        public float IdleRestMax => m_IdleRestMax;
        public float FailGraceSeconds => m_FailGraceSeconds;
        public float CompletionStagger => m_CompletionStagger;
        public float LockedSinkDepth => m_LockedSinkDepth;
        public float RevealDuration => m_RevealDuration;
        public float RefitDuration => m_RefitDuration;
        public float PopupDelay => m_PopupDelay;
        public float TouchMargin => m_TouchMargin;
    }
}
