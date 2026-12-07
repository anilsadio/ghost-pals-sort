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
        [SerializeField, Min(0f)] private float m_ArcHeight = 0.8f;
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

        public float RevealWipeDuration => m_RevealWipeDuration;
        public int RevealPoolSize => m_RevealPoolSize;
        public float StaggerDelay => m_StaggerDelay;
        public float LiftHeight => m_LiftHeight;
        public float SelectLift => m_SelectLift;
        public float TravelClearance => m_TravelClearance;
        public float LiftDuration => m_LiftDuration;
        public float TravelDuration => m_TravelDuration;
        public float ArcHeight => m_ArcHeight;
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
