using GhostPalsSort.Logic.Services;
using UnityEngine;

namespace GhostPalsSort.Config
{
    [CreateAssetMenu(menuName = "GhostPalsSort/HapticsConfig", fileName = "HapticsConfig")]
    public sealed class HapticsConfig : ScriptableObject
    {
        [SerializeField] private bool m_HapticsEnabled = true;
        [SerializeField] private HapticLevel m_Land = HapticLevel.Light;
        [SerializeField] private HapticLevel m_Lock = HapticLevel.Medium;
        [SerializeField] private HapticLevel m_Win = HapticLevel.Heavy;
        [SerializeField] private HapticLevel m_Fail = HapticLevel.Heavy;

        public bool HapticsEnabled => m_HapticsEnabled;
        public HapticLevel Land => m_Land;
        public HapticLevel Lock => m_Lock;
        public HapticLevel Win => m_Win;
        public HapticLevel Fail => m_Fail;
    }
}
