using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    public static class IdleRestTiming
    {
        public static float RestSpeed(float restMin, float restMax, float random01)
        {
            float seconds = Mathf.Lerp(restMin, restMax, Mathf.Clamp01(random01));
            return seconds <= 0.0001f ? 1000f : 1f / seconds;
        }

        public static float RestShare(float restMin, float restMax, float cycleSeconds)
        {
            float rest = Mathf.Max(0f, (restMin + restMax) * 0.5f);
            float cycle = Mathf.Max(0f, cycleSeconds);
            float total = rest + cycle;
            return total <= 0.0001f ? 0f : rest / total;
        }
    }
}
