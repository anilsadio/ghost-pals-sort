using GhostPalsSort.Logic.Undo;

namespace GhostPalsSort.Logic.Rules
{
    internal readonly struct MoveOutcome
    {
        public readonly int Moved;
        public readonly int Returned;
        public readonly bool Locked;
        public readonly bool Irreversible;
        public readonly int RevealedPalId;
        public readonly MoveRecord Record;

        public MoveOutcome(int moved, int returned, bool locked, bool irreversible, int revealedPalId, MoveRecord record)
        {
            Moved = moved;
            Returned = returned;
            Locked = locked;
            Irreversible = irreversible;
            RevealedPalId = revealedPalId;
            Record = record;
        }

        public bool Revealed => RevealedPalId != MysteryReveal.k_NoPal;
    }
}
