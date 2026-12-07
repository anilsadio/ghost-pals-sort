namespace GhostPalsSort.Presentation.Pal
{
    // One look a Pal can have (GoF State). Implementations are stateless flyweights; the per-Pal data lives in PalLook.
    internal interface IPalLookState
    {
        void Enter(PalLook look);
        void Exit(PalLook look);
        void FastForward(PalLook look, float multiplier);
    }
}
