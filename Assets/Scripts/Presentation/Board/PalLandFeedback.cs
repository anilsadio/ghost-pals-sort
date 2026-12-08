using System;
using GhostPalsSort.Config;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Presentation.Layout;

namespace GhostPalsSort.Presentation.Board
{
    // The land sound and haptic, timed by the animation: at most once per tube per interval, so a group landing
    // in one tube does not stack sounds.
    public sealed class PalLandFeedback
    {
        private const float k_MinInterval = 0.05f;

        private readonly IAudioService m_Audio;
        private readonly IHapticsService m_Haptics;
        private readonly HapticsConfig m_HapticsConfig;
        private readonly float[] m_LastPlayed;

        public PalLandFeedback(IAudioService audio, IHapticsService haptics, HapticsConfig hapticsConfig)
        {
            m_Audio = audio ?? throw new ArgumentNullException(nameof(audio));
            m_Haptics = haptics ?? throw new ArgumentNullException(nameof(haptics));
            m_HapticsConfig = hapticsConfig;
            m_LastPlayed = new float[BoardLayout.k_MaxTubes];
            Reset();
        }

        public void OnLanded(int tubeId, float now)
        {
            if (tubeId < 0 || tubeId >= m_LastPlayed.Length || now - m_LastPlayed[tubeId] < k_MinInterval)
            {
                return;
            }

            m_LastPlayed[tubeId] = now;
            m_Audio.Play(SfxId.Land);
            m_Haptics.Impact(m_HapticsConfig.Land);
        }

        public void Reset()
        {
            Array.Fill(m_LastPlayed, float.NegativeInfinity);
        }
    }
}
