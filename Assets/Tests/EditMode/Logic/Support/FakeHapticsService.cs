using System.Collections.Generic;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.Logic.Tests.Support
{
    public sealed class FakeHapticsService : IHapticsService
    {
        public List<HapticLevel> Impacts { get; } = new List<HapticLevel>();

        public void Impact(HapticLevel level)
        {
            Impacts.Add(level);
        }
    }
}
