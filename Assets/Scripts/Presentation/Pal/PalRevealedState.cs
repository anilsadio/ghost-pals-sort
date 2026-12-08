using UnityEngine;

namespace GhostPalsSort.Presentation.Pal
{
    // The Pal's own color and face, normal or dimmed (a locked tube). A color without a dimmed material stays normal;
    // a color without a face mesh keeps the current mesh.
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

            look.ShowMesh(sets.GetMesh(look.PalColor));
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
