using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Undo;

namespace GhostPalsSort.Logic.Session
{
    public sealed class GameSession : IGameSession, IBoardReader
    {
        private readonly IGameEventSink m_Sink;
        private readonly SelectionMachine m_Selection = new SelectionMachine();
        private readonly UndoHistory m_History = new UndoHistory();
        private readonly BoosterState m_Booster = new BoosterState();

        private BoardModel m_Board;
        private int m_LevelIndex;
        private bool m_HasMoves = true;

        public GameSession(IGameEventSink sink)
        {
            m_Sink = sink ?? throw new ArgumentNullException(nameof(sink));
        }

        public IBoardReader Board => this;

        internal BoardModel CurrentBoard => m_Board;
        public bool IsFinished { get; private set; }
        public int TubeCount => m_Board == null ? 0 : m_Board.TubeCount;
        public int TargetCapacity => m_Board == null ? 0 : m_Board.TargetCapacity;

        public TubeKind GetKind(int tubeId)
        {
            return RequireBoard().GetKind(tubeId);
        }

        public int GetCapacity(int tubeId)
        {
            return RequireBoard().GetCapacity(tubeId);
        }

        public int GetCount(int tubeId)
        {
            return RequireBoard().GetCount(tubeId);
        }

        public Pal GetPal(int tubeId, int slot)
        {
            return RequireBoard().GetPal(tubeId, slot);
        }

        public bool IsLocked(int tubeId)
        {
            return RequireBoard().IsLocked(tubeId);
        }

        public bool IsCovered(int tubeId)
        {
            return RequireBoard().IsCovered(tubeId);
        }

        public bool IsClosed(int tubeId)
        {
            return RequireBoard().IsClosed(tubeId);
        }

        public PalColor GetBoundColor(int tubeId)
        {
            return RequireBoard().GetBoundColor(tubeId);
        }

        public PalColor GetCoverColor(int tubeId)
        {
            return RequireBoard().GetCoverColor(tubeId);
        }

        public int GetGiverRemaining(int tubeId)
        {
            return RequireBoard().GetGiverRemaining(tubeId);
        }

        public int GetVisibleSlots(int tubeId)
        {
            return RequireBoard().GetVisibleSlots(tubeId);
        }

        public float GetTubeX(int tubeId)
        {
            return RequireBoard().GetTubeX(tubeId);
        }

        public float GetTubeY(int tubeId)
        {
            return RequireBoard().GetTubeY(tubeId);
        }

        public int ShelfCount => m_Board == null ? 0 : m_Board.ShelfCount;

        public float TubeScale => m_Board == null ? 1f : m_Board.TubeScale;

        public float GetShelfX(int index)
        {
            return RequireBoard().GetShelfX(index);
        }

        public float GetShelfY(int index)
        {
            return RequireBoard().GetShelfY(index);
        }

        public float GetShelfWidthScale(int index)
        {
            return RequireBoard().GetShelfWidthScale(index);
        }

        public void Start(LevelData level, int levelIndex, bool boostersUnlocked = true)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            m_Board = LevelBuilder.Build(level);
            m_LevelIndex = levelIndex;
            m_Selection.Clear();
            m_History.Clear();
            m_Booster.Reset(boostersUnlocked);
            m_HasMoves = true;
            IsFinished = false;

            m_Sink.OnLevelStarted(new LevelStartedMessage(levelIndex));
            RefreshBoosterState();
            CheckMoves();
        }

        public void Tap(int tubeId)
        {
            if (m_Board == null || IsFinished)
            {
                return;
            }

            int tube = tubeId >= 0 && tubeId < m_Board.TubeCount ? tubeId : TapResult.k_NoTube;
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
            if (m_Board == null || IsFinished || !m_Booster.Unlocked || m_History.Count == 0)
            {
                return;
            }

            if (m_Selection.IsSelecting)
            {
                EmitDropped(m_Selection.Clear());
            }

            m_History.TryPop(out MoveRecord record);
            MoveExecutor.ApplyUndo(m_Board, record, m_Sink);
            RefreshBoosterState();
            CheckMoves();
        }

        public void UseExtraTube()
        {
            if (m_Board == null || IsFinished || !m_Booster.Unlocked || m_Board.ExtraTubeUsed)
            {
                return;
            }

            TubeModel tube = LevelBuilder.CreateExtraTube(m_Board);
            m_Board.AddTube(tube);
            m_Board.ExtraTubeUsed = true;

            m_Sink.OnExtraTubeAdded(new ExtraTubeAddedMessage(tube.Id));
            RefreshBoosterState();
            CheckMoves();
        }

        private BoardModel RequireBoard()
        {
            if (m_Board == null)
            {
                throw new InvalidOperationException("Session has not been started");
            }

            return m_Board;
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

            RefreshBoosterState();

            if (outcome.Locked && m_Board.LockedColorCount == m_Board.ColorCount)
            {
                IsFinished = true;
                m_Sink.OnLevelWon(new LevelWonMessage(m_LevelIndex));
                return;
            }

            CheckMoves();
        }

        private void CheckMoves()
        {
            bool hasMoves = MoveFinder.HasAnyMove(m_Board);
            if (hasMoves == m_HasMoves)
            {
                return;
            }

            m_HasMoves = hasMoves;
            if (hasMoves)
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
            if (m_Booster.Refresh(m_History.Count, m_Board.ExtraTubeUsed))
            {
                EmitBoosterState();
            }
        }

        private void EmitBoosterState()
        {
            m_Sink.OnBoosterStateChanged(new BoosterStateChangedMessage(m_Booster.CanUndo, m_Booster.CanExtraTube, m_Booster.Unlocked));
        }

        private void EmitLifted(int tubeId)
        {
            int count = MoveRules.GetTopGroup(m_Board.GetTube(tubeId)).Count;
            m_Sink.OnGroupLifted(new GroupLiftedMessage(tubeId, count));
        }

        private void EmitDropped(int tubeId)
        {
            int count = MoveRules.GetTopGroup(m_Board.GetTube(tubeId)).Count;
            m_Sink.OnGroupDropped(new GroupDroppedMessage(tubeId, count));
        }
    }
}
