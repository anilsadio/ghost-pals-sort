using DG.Tweening;

namespace GhostPalsSort.Presentation.Pal
{
    // Timing of one Pal motion: wait Delay, optionally run LeadInCallback and wait LeadIn, then move along the route
    // over Duration with Ease.
    public readonly struct MotionSpec
    {
        public readonly float Delay;
        public readonly float Duration;
        public readonly Ease Ease;
        public readonly float LeadIn;
        public readonly TweenCallback LeadInCallback;

        public MotionSpec(float delay, float duration, Ease ease, float leadIn = 0f, TweenCallback leadInCallback = null)
        {
            Delay = delay;
            Duration = duration;
            Ease = ease;
            LeadIn = leadIn;
            LeadInCallback = leadInCallback;
        }
    }
}
