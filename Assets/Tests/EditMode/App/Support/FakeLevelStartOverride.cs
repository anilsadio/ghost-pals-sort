using GhostPalsSort.App.Flow;

namespace GhostPalsSort.App.Tests.Support
{
    public sealed class FakeLevelStartOverride : ILevelStartOverride
    {
        private LevelStartRequest? m_Request;

        public int TakeCount { get; private set; }

        public void Set(LevelStartRequest request)
        {
            m_Request = request;
        }

        public bool TryTake(out LevelStartRequest request)
        {
            TakeCount++;
            request = m_Request.GetValueOrDefault();
            bool hasRequest = m_Request.HasValue;
            m_Request = null;
            return hasRequest;
        }
    }
}
