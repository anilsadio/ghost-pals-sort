using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Undo;

namespace GhostPalsSort.Logic.Session
{
    public sealed class GameSession : IGameSession
    {
        private readonly IGameEventSink m_Sink;
        private readonly BoardReader m_Reader = new BoardReader();
        private readonly SelectionMachine m_Selection = new SelectionMachine();
        private readonly UndoHistory m_History = new UndoHistory();
        private readonly BoosterState m_Booster = new BoosterState();
        private readonly MoveAvailabilityTracker m_Moves = new MoveAvailabilityTracker();

        private BoardModel m_Board;
        private int m_LevelIndex;

        public GameSession(IGameEventSink sink)
        {
            m_Sink = sink ?? throw new ArgumentNullException(nameof(sink));
        }

        public IBoardReader Board => m_Reader;
        public bool IsFinished { get; private set; }

        internal BoardModel CurrentBoard => m_Board;

        private bool CanAct => m_Board != null && !IsFinished;

        public void Start(LevelData level, int levelIndex, bool boostersUnlocked)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            m_Board = LevelBuilder.Build(level);
            m_Reader.Attach(m_Board, level);
            m_LevelIndex = levelIndex;
            m_Selection.Clear();
            m_History.Clear();
            m_Booster.Reset(boostersUnlocked);
            m_Moves.Reset();
            IsFinished = false;

            m_Sink.OnLevelStarted(new LevelStartedMessage(levelIndex, level.Difficulty));
            AfterBoardChanged();
        }

        public void Tap(int tubeId)
        {
            if (!CanAct)
            {
                return;
            }

            int tube = tubeId >= 0 && tubeId < m_Board.TubeCount ? tubeId : TubeIds.k_NoTube;
            TapResult result = m_Selection.Tap(m_Board, tube);
            switch (result.Kind)
            {
                case TapResultKind.Lifted:
                    EmitLifted(result.SourceTube);
                    break;
                case TapResultKind.Dropped:
                    EmitDropped(result.SourceTube);
                    break;
                case TapResultKind.Switched:
                    EmitDropped(result.SourceTube);
                    EmitLifted(result.TargetTube);
                    break;
                case TapResultKind.MoveRequested:
                    ApplyMove(result.SourceTube, result.TargetTube);
                    break;
            }
        }

        public void Undo()
        {
            if (!CanAct || !m_Booster.Unlocked || !m_History.TryPop(out MoveRecord record))
            {
                return;
            }

            if (m_Selection.IsSelecting)
            {
                EmitDropped(m_Selection.Clear());
            }

            MoveExecutor.Revert(m_Board, record, m_Sink);
            AfterBoardChanged();
        }

        public void UseExtraTube()
        {
            if (!CanAct || !m_Booster.Unlocked || m_Booster.ExtraTubeUsed)
            {
                return;
            }

            TubeModel tube = LevelBuilder.CreateExtraTube(m_Board);
            m_Board.AddTube(tube);
            m_Booster.MarkExtraTubeUsed();

            m_Sink.OnExtraTubeAdded(new ExtraTubeAddedMessage(tube.Id));
            AfterBoardChanged();
        }

        private void ApplyMove(int srcId, int dstId)
        {
            MoveOutcome outcome = MoveExecutor.Apply(m_Board, srcId, dstId, m_Sink);
            if (outcome.Irreversible)
            {
                m_History.Clear();
            }
            else
            {
                m_History.Push(outcome.Record);
            }

            // Win takes priority: the last lock never reports NoMoves.
            if (outcome.Locked && m_Board.IsSolved)
            {
                RefreshBoosterState();
                IsFinished = true;
                m_Sink.OnLevelWon(new LevelWonMessage(m_LevelIndex));
                return;
            }

            AfterBoardChanged();
        }

        private void AfterBoardChanged()
        {
            RefreshBoosterState();
            if (!m_Moves.Update(MoveFinder.HasAnyMove(m_Board)))
            {
                return;
            }

            if (m_Moves.HasMoves)
            {
                m_Sink.OnMovesRestored(new MovesRestoredMessage());
            }
            else
            {
                m_Sink.OnNoMoves(new NoMovesMessage());
            }
        }

        private void RefreshBoosterState()
        {
            if (m_Booster.Refresh(m_History.Count))
            {
                m_Sink.OnBoosterStateChanged(new BoosterStateChangedMessage(
                    m_Booster.Unlocked, m_Booster.UndoCount, m_Booster.ExtraTubesLeft));
            }
        }

        private void EmitLifted(int tubeId)
        {
            m_Sink.OnGroupLifted(new GroupLiftedMessage(tubeId, TopGroupCount(tubeId)));
        }

        private void EmitDropped(int tubeId)
        {
            m_Sink.OnGroupDropped(new GroupDroppedMessage(tubeId, TopGroupCount(tubeId)));
        }

        private int TopGroupCount(int tubeId)
        {
            return MoveRules.GetTopGroup(m_Board.GetTube(tubeId)).Count;
        }
    }
}
