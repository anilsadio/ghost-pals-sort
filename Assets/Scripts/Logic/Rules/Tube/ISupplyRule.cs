using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    /// <summary>
    /// Supply axis of a tube: how much it can take and what happens when Pals leave it.
    /// Implementations are stateless shared instances (Flyweight); per-tube data lives on <see cref="TubeModel"/>.
    /// </summary>
    internal interface ISupplyRule
    {
        /// <summary>Number of Pals the tube can receive now.</summary>
        int FreeSlots(TubeModel tube);

        /// <summary>True when an empty tube of this kind is a valid drop target.</summary>
        bool CanBeEmptyTarget(TubeModel tube);

        /// <summary>True when taking the last Pal triggers a supply effect (refill or close).</summary>
        bool ReactsToEmptying(TubeModel tube);

        /// <summary>
        /// Called after Pals were taken from the top. May mutate the tube passed in (refill from its queue or close it)
        /// and reports what happened.
        /// </summary>
        SupplyResult OnTopTaken(TubeModel tube);
    }
}
