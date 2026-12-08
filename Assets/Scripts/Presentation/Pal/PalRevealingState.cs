using DG.Tweening;
using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // The Mystery wipe: a borrowed Pal_Hidden clone loses its hidden look top-down (_QuestionIntensity 1 -> 0);
    // the uncovered part is lit like the Pal's color material in that color (_RevealColor), so the swap to it
    // at the end does not show. The color's face shows from the wipe start. Then the Pal becomes Revealed. Leaving early (fast-forward kill, re-color,
    // despawn) skips the rest of the wipe; the clone always goes back to its pool.
    internal sealed class PalRevealingState : IPalLookState
    {
        public static readonly PalRevealingState Instance = new();

        private static readonly int s_RevealColorId = Shader.PropertyToID("_RevealColor");
        private static readonly int s_QuestionIntensityId = Shader.PropertyToID("_QuestionIntensity");

        private PalRevealingState()
        {
        }

        public void Enter(PalLook look)
        {
            look.ShowMesh(look.MaterialSets.GetMesh(look.PalColor));
            Material clone = look.WipeClone;
            clone.SetColor(s_RevealColorId, look.WipeTint);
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
