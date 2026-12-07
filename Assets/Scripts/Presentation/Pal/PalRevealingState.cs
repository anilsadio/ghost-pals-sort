using DG.Tweening;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // The Mystery wipe: a borrowed Pal_Hidden clone tinted to the true color loses its question marks
    // (_QuestionIntensity 1 -> 0), then the Pal becomes Revealed. Leaving early (fast-forward kill, re-color,
    // despawn) skips the rest of the wipe; the clone always goes back to its pool.
    internal sealed class PalRevealingState : IPalLookState
    {
        public static readonly PalRevealingState Instance = new();

        private static readonly int s_BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int s_QuestionIntensityId = Shader.PropertyToID("_QuestionIntensity");

        private PalRevealingState()
        {
        }

        public void Enter(PalLook look)
        {
            Material clone = look.WipeClone;
            clone.SetColor(s_BaseColorId, look.WipeTint);
            clone.SetFloat(s_QuestionIntensityId, 1f);
            look.ShowWipeClone();
            look.Wipe = clone.DOFloat(0f, s_QuestionIntensityId, look.WipeDuration)
                .SetEase(Ease.InOutSine)
                .OnComplete(look.WipeDoneCallback);
        }

        public void Exit(PalLook look)
        {
            Tween wipe = look.Wipe;
            look.Wipe = null;
            if (wipe != null && wipe.IsActive())
            {
                wipe.Kill();
            }

            look.ReturnWipeClone();
        }

        public void FastForward(PalLook look, float multiplier)
        {
            Tween wipe = look.Wipe;
            if (wipe != null && wipe.IsActive())
            {
                wipe.timeScale = multiplier;
            }
        }
    }
}
