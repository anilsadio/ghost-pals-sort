using GhostPalsSort.Logic.Services;
using UnityEngine;

namespace GhostPalsSort.Config
{
    [CreateAssetMenu(menuName = "GhostPalsSort/HapticsConfig", fileName = "HapticsConfig")]
    public sealed class HapticsConfig : ScriptableObject
    {
        [Tooltip("Master switch for haptic feedback.")]
        [SerializeField] private bool m_HapticsEnabled = true;
        [Tooltip("Feedback when a group lands in a tube.")]
        [SerializeField] private HapticLevel m_Land = HapticLevel.Light;
        [Tooltip("Feedback when a tube locks.")]
        [SerializeField] private HapticLevel m_Lock = HapticLevel.Medium;
        [Tooltip("Feedback when the level is won.")]
        [SerializeField] private HapticLevel m_Win = HapticLevel.Heavy;
        [Tooltip("Feedback when the level fails.")]
        [SerializeField] private HapticLevel m_Fail = HapticLevel.Heavy;

        public bool HapticsEnabled => m_HapticsEnabled;
        public HapticLevel Land => m_Land;
        public HapticLevel Lock => m_Lock;
        public HapticLevel Win => m_Win;
        public HapticLevel Fail => m_Fail;
    }
}
