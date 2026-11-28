using System;

namespace GhostPalsSort.Logic.Flow
{
    public sealed class FailTimer
    {
        public bool IsRunning { get; private set; }
        public float Remaining { get; private set; }

        public void Begin(float seconds)
        {
            if (seconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            Remaining = seconds;
            IsRunning = true;
        }

        public void Cancel()
        {
            IsRunning = false;
            Remaining = 0f;
        }

        public bool Tick(float deltaTime)
        {
            if (!IsRunning)
            {
                return false;
            }

            Remaining -= deltaTime;
            if (Remaining > 0f)
            {
                return false;
            }

            Remaining = 0f;
            IsRunning = false;
            return true;
        }
    }
}
