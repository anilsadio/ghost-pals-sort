using System.Collections.Generic;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.Logic.Tests.Support
{
    public sealed class FakeAudioService : IAudioService
    {
        public List<SfxId> PlayedSfx { get; } = new List<SfxId>();

        public void Play(SfxId id)
        {
            PlayedSfx.Add(id);
        }
    }
}
