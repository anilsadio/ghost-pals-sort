using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.App.Services
{
    /// <summary>Decorator: forwards to the platform haptics only while the config and the player setting are both on.</summary>
    public sealed class ConfiguredHapticsService : IHapticsService
    {
        private readonly IHapticsService m_Inner;
        private readonly HapticsConfig m_Config;
        private readonly IGameSettings m_Settings;

        public ConfiguredHapticsService(IHapticsService inner, HapticsConfig config, IGameSettings settings)
        {
            m_Inner = inner;
            m_Config = config;
            m_Settings = settings;
        }

        public void Impact(HapticLevel level)
        {
            if (m_Config.HapticsEnabled && m_Settings.HapticsOn)
            {
                m_Inner.Impact(level);
            }
        }
    }
}
