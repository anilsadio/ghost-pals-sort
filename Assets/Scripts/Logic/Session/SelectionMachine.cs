using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;

namespace GhostPalsSort.Logic.Session
{
    // Two states: Waiting (no tube selected) and Selected(tube). The selected tube id is the state.
    internal sealed class SelectionMachine
    {
        public int SelectedTube { get; private set; } = TubeIds.k_NoTube;
        public bool IsSelecting => SelectedTube != TubeIds.k_NoTube;

        public TapResult Tap(BoardModel board, int tubeId)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            return IsSelecting ? TapWhileSelected(board, tubeId) : TapWhileWaiting(board, tubeId);
        }

        public int Clear()
        {
            int previous = SelectedTube;
            SelectedTube = TubeIds.k_NoTube;
            return previous;
        }

        private TapResult TapWhileWaiting(BoardModel board, int tubeId)
        {
            if (tubeId == TubeIds.k_NoTube || !MoveRules.GetTopGroup(board.GetTube(tubeId)).IsValid)
            {
                return TapResult.None;
            }

            SelectedTube = tubeId;
            return TapResult.Lifted(tubeId);
        }

        private TapResult TapWhileSelected(BoardModel board, int tubeId)
        {
            int selected = SelectedTube;
            if (tubeId == TubeIds.k_NoTube || tubeId == selected)
            {
                return Drop(selected);
            }

            TubeModel source = board.GetTube(selected);
            TubeModel target = board.GetTube(tubeId);
            TopGroup group = MoveRules.GetTopGroup(source);
            if (group.IsValid && MoveRules.IsValidTarget(source, target, group.Color))
            {
                Clear();
                return TapResult.MoveRequested(selected, tubeId);
            }

            if (MoveRules.GetTopGroup(target).IsValid)
            {
                SelectedTube = tubeId;
                return TapResult.Switched(selected, tubeId);
            }

            return Drop(selected);
        }

        private TapResult Drop(int tubeId)
        {
            Clear();
            return TapResult.Dropped(tubeId);
        }
    }
}
