namespace GhostPalsSort.Presentation.Pal
{
    // Mystery: the question-mark material on body and eyes; the true color stays unknown to the view.
    internal sealed class PalHiddenState : IPalLookState
    {
        public static readonly PalHiddenState Instance = new();

        private PalHiddenState()
        {
        }

        public void Enter(PalLook look)
        {
            if (look.MaterialSets != null)
            {
                look.ShowMaterials(look.MaterialSets.Mystery);
            }
        }

        public void Exit(PalLook look)
        {
        }

        public void FastForward(PalLook look, float multiplier)
        {
        }
    }
}
