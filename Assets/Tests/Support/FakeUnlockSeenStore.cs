using System.Collections.Generic;
using GhostPalsSort.Logic.Services;

namespace GhostPalsSort.Tests.Support
{
    public sealed class FakeUnlockSeenStore : IUnlockSeenStore
    {
        private readonly HashSet<string> m_Seen = new();

        public bool IsSeen(string id)
        {
            return m_Seen.Contains(id);
        }

        public void MarkSeen(string id)
        {
            m_Seen.Add(id);
        }
    }
}
