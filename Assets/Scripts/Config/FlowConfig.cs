using UnityEngine;

namespace GhostPalsSort.Config
{
    // Pacing of the level flow: when a fail or win becomes a popup, and how fast the board refits.
    [CreateAssetMenu(menuName = "GhostPalsSort/FlowConfig", fileName = "FlowConfig")]
    public sealed class FlowConfig : ScriptableObject
    {
        [Tooltip("Seconds the board may have no valid move before the No Moves Left popup shows. Undo or Extra tube cancels it.")]
        [SerializeField, Min(0f)] private float m_FailGraceSeconds = 2f;
        [Tooltip("Seconds between the win presentation ending and the Level Complete popup showing.")]
        [SerializeField, Min(0f)] private float m_PopupDelay = 0.3f;
        [Tooltip("Seconds the board takes to refit after the Extra tube appears (input is blocked meanwhile).")]
        [SerializeField, Range(0.05f, 0.4f)] private float m_RefitDuration = 0.35f;

        public float FailGraceSeconds => m_FailGraceSeconds;
        public float PopupDelay => m_PopupDelay;
        public float RefitDuration => m_RefitDuration;
    }
}
