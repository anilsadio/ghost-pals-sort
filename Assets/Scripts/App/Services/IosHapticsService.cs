#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.App.Services
{
    public sealed class IosHapticsService : IHapticsService
    {
        public void Impact(HapticLevel level)
        {
            GhostPalsHaptics_Impact((int)level);
        }

        [DllImport("__Internal")]
        private static extern void GhostPalsHaptics_Impact(int level);
    }
}
#endif
