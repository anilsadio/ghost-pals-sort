using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.App.Services
{
    /// <summary>Decorator: forwards to the platform haptics only while <see cref="HapticsConfig.HapticsEnabled"/> is on.</summary>
    public sealed class ConfiguredHapticsService : IHapticsService
    {
        private readonly IHapticsService m_Inner;
        private readonly HapticsConfig m_Config;

        public ConfiguredHapticsService(IHapticsService inner, HapticsConfig config)
        {
            m_Inner = inner;
            m_Config = config;
        }

        public void Impact(HapticLevel level)
        {
            if (m_Config.HapticsEnabled)
            {
                m_Inner.Impact(level);
            }
        }
    }
}
