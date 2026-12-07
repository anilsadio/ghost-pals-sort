using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // The Pal's own color, normal or dimmed (a locked tube). A color without a dimmed material stays normal.
    internal sealed class PalRevealedState : IPalLookState
    {
        public static readonly PalRevealedState Instance = new();

        private PalRevealedState()
        {
        }

        public void Enter(PalLook look)
        {
            PalMaterialSets sets = look.MaterialSets;
            if (sets == null)
            {
                return;
            }

            Material[] dimmed = look.IsDimmed ? sets.Get(look.PalColor, true) : null;
            look.ShowMaterials(dimmed ?? sets.Get(look.PalColor, false));
        }

        public void Exit(PalLook look)
        {
        }

        public void FastForward(PalLook look, float multiplier)
        {
        }
    }
}
