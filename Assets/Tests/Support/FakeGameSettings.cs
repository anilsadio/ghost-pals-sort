using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.Tests.Support
{
    public sealed class FakeGameSettings : IGameSettings
    {
        public bool SoundOn { get; private set; } = true;
        public bool HapticsOn { get; private set; } = true;

        public void SetSoundOn(bool value)
        {
            SoundOn = value;
        }

        public void SetHapticsOn(bool value)
        {
            HapticsOn = value;
        }
    }
}
