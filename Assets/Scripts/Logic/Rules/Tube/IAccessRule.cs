using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    /// <summary>
    /// Access axis of a tube: whether players can take from it or drop onto it, and what opens it.
    /// Implementations are stateless shared instances (Flyweight); per-tube data lives on <see cref="TubeModel"/>.
    /// </summary>
    internal interface IAccessRule
    {
        /// <summary>True when the tube's top group may be lifted.</summary>
        bool CanSelect(TubeModel tube);

        /// <summary>True when Pals may be placed into the tube.</summary>
        bool CanReceive(TubeModel tube);

        /// <summary>
        /// Opens the tube when <paramref name="lockedColor"/> was just locked and the tube waits for it.
        /// Mutates the tube passed in; returns true only when it opened now.
        /// </summary>
        bool TryOpen(TubeModel tube, PalColor lockedColor);
    }
}
