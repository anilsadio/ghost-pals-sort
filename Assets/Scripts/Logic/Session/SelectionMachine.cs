using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;

namespace GhostPalsSort.Logic.Session
{
    public sealed class SelectionMachine
    {
        public bool IsSelecting { get; private set; }
        public int SelectedTube { get; private set; } = TapResult.k_NoTube;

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
            IsSelecting = false;
            SelectedTube = TapResult.k_NoTube;
            return previous;
        }

        private TapResult TapWhileWaiting(BoardModel board, int tubeId)
        {
            if (tubeId < 0 || !MoveRules.GetTopGroup(board.GetTube(tubeId)).IsValid)
            {
                return TapResult.None();
            }

            Select(tubeId);
            return TapResult.Lifted(tubeId);
        }

        private TapResult TapWhileSelected(BoardModel board, int tubeId)
        {
            int selected = SelectedTube;
            if (tubeId < 0 || tubeId == selected)
            {
                return Drop(selected);
            }

            TubeModel target = board.GetTube(tubeId);
            if (target.IsLocked || (!target.Access.CanSelect(target) && !target.Access.CanReceive(target)))
            {
                return Drop(selected);
            }

            TubeModel source = board.GetTube(selected);
            TopGroup group = MoveRules.GetTopGroup(source);
            if (group.IsValid && MoveRules.IsValidTarget(source, target, group.Color))
            {
                Clear();
                return TapResult.MoveRequested(selected, tubeId);
            }

            if (MoveRules.GetTopGroup(target).IsValid)
            {
                Select(tubeId);
                return TapResult.Switched(selected, tubeId);
            }

            return Drop(selected);
        }

        private void Select(int tubeId)
        {
            IsSelecting = true;
            SelectedTube = tubeId;
        }

        private TapResult Drop(int tubeId)
        {
            Clear();
            return TapResult.Dropped(tubeId);
        }
    }
}
