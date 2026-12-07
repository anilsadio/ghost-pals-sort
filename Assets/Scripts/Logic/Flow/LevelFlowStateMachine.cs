namespace GhostPalsSort.Logic.Flow
{
    // Lifecycle of one level in play. Transition table (anything else is refused and leaves the state unchanged):
    //   any           -> Loading        (start, restart, next, debug jump)
    //   Loading       -> Playing        (board built)
    //   Playing       -> FailGrace      (no valid move left)
    //   Playing       -> WinPresenting  (last color locked)
    //   FailGrace     -> Playing        (undo or extra tube restored a move)
    //   FailGrace     -> FailPopup      (grace elapsed)
    //   WinPresenting -> WinPopup       (completion animations done)
    public sealed class LevelFlowStateMachine
    {
        public LevelFlowState State { get; private set; } = LevelFlowState.Loading;

        public bool IsLevelOver => State == LevelFlowState.FailPopup
            || State == LevelFlowState.WinPresenting
            || State == LevelFlowState.WinPopup;

        public bool TryEnter(LevelFlowState next)
        {
            if (!IsAllowed(State, next))
            {
                return false;
            }

            State = next;
            return true;
        }

        private static bool IsAllowed(LevelFlowState from, LevelFlowState to)
        {
            if (to == LevelFlowState.Loading)
            {
                return true;
            }

            return (from, to) switch
            {
                (LevelFlowState.Loading, LevelFlowState.Playing) => true,
                (LevelFlowState.Playing, LevelFlowState.FailGrace) => true,
                (LevelFlowState.Playing, LevelFlowState.WinPresenting) => true,
                (LevelFlowState.FailGrace, LevelFlowState.Playing) => true,
                (LevelFlowState.FailGrace, LevelFlowState.FailPopup) => true,
                (LevelFlowState.WinPresenting, LevelFlowState.WinPopup) => true,
                _ => false
            };
        }
    }
}
