using System;

namespace GhostPalsSort.Logic.Flow
{
    public sealed class OnboardingChain
    {
        private readonly int m_Length;

        public OnboardingChain(int length)
        {
            if (length < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            m_Length = length;
        }

        public bool SkipsWinPopup(int rawIndex)
        {
            return rawIndex >= 0 && rawIndex < m_Length - 1;
        }
    }
}
