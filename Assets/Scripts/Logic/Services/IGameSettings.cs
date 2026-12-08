namespace GhostPalsSort.Logic.Services
{
    public interface IGameSettings
    {
        bool SoundOn { get; }
        bool HapticsOn { get; }

        void SetSoundOn(bool value);
        void SetHapticsOn(bool value);
    }
}
