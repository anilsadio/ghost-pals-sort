namespace GhostPalsSort.Presentation.Layout
{
    // The top of the play area in world units: the safe area's top minus the top HUD band. Moving Pals stay below it.
    public interface IFlightCeiling
    {
        float WorldTopY { get; }
    }
}
