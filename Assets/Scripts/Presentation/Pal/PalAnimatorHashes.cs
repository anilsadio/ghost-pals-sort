using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    public static class PalAnimatorHashes
    {
        public static readonly int Idle = Animator.StringToHash("Idle");
        public static readonly int IdleRest = Animator.StringToHash("IdleRest");
        public static readonly int RestSpeed = Animator.StringToHash("RestSpeed");
        public static readonly int Hover = Animator.StringToHash("Hover");
        public static readonly int Land = Animator.StringToHash("Land");
        public static readonly int Sleep = Animator.StringToHash("Sleep");
        public static readonly int SleepIdle = Animator.StringToHash("SleepIdle");
        public static readonly int Reveal = Animator.StringToHash("Reveal");

        public static int For(PalVisualState state)
        {
            return state switch
            {
                PalVisualState.Hover => Hover,
                PalVisualState.Land => Land,
                PalVisualState.Sleep => Sleep,
                PalVisualState.SleepIdle => SleepIdle,
                PalVisualState.Reveal => Reveal,
                _ => Idle
            };
        }
    }
}
