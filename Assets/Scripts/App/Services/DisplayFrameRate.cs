using System;
using UnityEngine;

namespace GhostPalsSort.App.Services
{
    /// <summary>Frame rate follows the display: its highest supported refresh rate, not a fixed 60.</summary>
    public static class DisplayFrameRate
    {
        public const int FallbackFrameRate = 60;

        /// <summary>Applies the display's highest refresh rate as the target frame rate.</summary>
        public static void Apply()
        {
            double highest = Screen.currentResolution.refreshRateRatio.value;
            Resolution[] resolutions = Screen.resolutions;
            for (int resolutionIndex = 0; resolutionIndex < resolutions.Length; resolutionIndex++)
            {
                double refreshRate = resolutions[resolutionIndex].refreshRateRatio.value;
                if (refreshRate > highest)
                {
                    highest = refreshRate;
                }
            }

            Application.targetFrameRate = ToTargetFrameRate(highest);
        }

        public static int ToTargetFrameRate(double refreshRate)
        {
            int rounded = (int)Math.Round(refreshRate);
            return rounded > 0 ? rounded : FallbackFrameRate;
        }
    }
}
