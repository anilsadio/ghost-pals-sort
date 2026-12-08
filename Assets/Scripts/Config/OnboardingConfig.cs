using UnityEngine;

namespace GhostPalsSort.Config
{
    // First-session chain length and where the roster loops once it is played through.
    [CreateAssetMenu(menuName = "GhostPalsSort/OnboardingConfig", fileName = "OnboardingConfig")]
    public sealed class OnboardingConfig : ScriptableObject
    {
        [Tooltip("Levels 1 .. N-1 skip the Level Complete popup and go straight to the next level; level N shows it.")]
        [SerializeField, Min(1)] private int m_ChainLength = 4;

        [Tooltip("1-based roster level the game continues with after the last roster level.")]
        [SerializeField, Min(1)] private int m_LoopStartLevel = 21;

        public int ChainLength => m_ChainLength;
        public int LoopStartIndex => m_LoopStartLevel - 1;

        public void WarnIfLoopStartPastRoster(int rosterCount)
        {
            if (LoopStartIndex >= rosterCount)
            {
                Debug.LogWarning($"OnboardingConfig: loop start level {m_LoopStartLevel} is past the roster ({rosterCount} levels).", this);
            }
        }
    }
}
