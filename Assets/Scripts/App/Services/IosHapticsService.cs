#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.App.Services
{
    public sealed class IosHapticsService : IHapticsService
    {
        private readonly HapticsConfig m_Config;

        public IosHapticsService(HapticsConfig config)
        {
            m_Config = config;
        }

        public void Impact(HapticLevel level)
        {
            if (!m_Config.HapticsEnabled)
            {
                return;
            }

            GhostPalsHaptics_Impact((int)level);
        }

        [DllImport("__Internal")]
        private static extern void GhostPalsHaptics_Impact(int level);
    }
}
#endif
