using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Rules.Tube
{
    /// <summary>
    /// Lock axis of a tube: when its contents count as sorted. Lock rules judge true colors, hidden Pals included.
    /// Implementations are stateless shared instances (Flyweight) and never mutate the tube.
    /// </summary>
    internal interface ILockRule
    {
        /// <summary>True when the tube, as it is now, is complete and should lock.</summary>
        bool CanLock(TubeModel tube, BoardModel board);

        /// <summary>
        /// True when the tube would lock after <paramref name="count"/> Pals of <paramref name="color"/> are added on top.
        /// Used to rank moves without applying them.
        /// </summary>
        bool WouldLockWith(TubeModel tube, PalColor color, int count, BoardModel board);

        /// <summary>
        /// True when the tube may ever lock on <paramref name="color"/>, whatever it holds now. The caller passes
        /// whether the color owns a Color tube (BoardModel.HasBoundTubeFor), so a loop over tubes asks it once.
        /// </summary>
        bool Accepts(TubeModel tube, PalColor color, bool colorHasBoundTube);
    }
}
