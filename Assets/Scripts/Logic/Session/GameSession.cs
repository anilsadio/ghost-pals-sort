using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Logic.Undo;

namespace GhostPalsSort.Logic.Session
{
    public sealed class GameSession : IGameSession, IMoveHints
    {
        private readonly IGameEventSink m_Sink;
        private readonly IInventoryService m_Inventory;
        private readonly BoardReader m_Reader = new BoardReader();
        private readonly SelectionMachine m_Selection = new SelectionMachine();
        private readonly UndoHistory m_History = new UndoHistory();
        private readonly BoosterState m_Booster = new BoosterState();
        private readonly MoveAvailabilityTracker m_Moves = new MoveAvailabilityTracker();

        private BoardModel m_Board;
        private int m_LevelIndex;
        private int m_ReportedUndoStock;
        private int m_ReportedExtraStock;
        private bool m_SpendingBooster;

        public GameSession(IGameEventSink sink, IInventoryService inventory)
        {
            m_Sink = sink ?? throw new ArgumentNullException(nameof(sink));
            m_Inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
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

        public bool CanDrop(int sourceTube, int targetTube)
        {
            if (m_Board == null || sourceTube < 0 || sourceTube >= m_Board.TubeCount
                || targetTube < 0 || targetTube >= m_Board.TubeCount)
            {
                return false;
            }

            TubeModel source = m_Board.GetTube(sourceTube);
            TopGroup group = MoveRules.GetTopGroup(source);
            return group.Count > 0 && MoveRules.IsValidTarget(source, m_Board.GetTube(targetTube), group.Color);
        }

        public void Undo()
        {
            if (!CanAct || !m_Booster.Unlocked || m_History.Count == 0 || !SpendBooster(InventoryItemType.Undo))
            {
                return;
            }

            m_History.TryPop(out MoveRecord record);

            if (m_Selection.IsSelecting)
            {
                EmitDropped(m_Selection.Clear());
            }

            MoveExecutor.Revert(m_Board, record, m_Sink);
            AfterBoardChanged();
        }

        public void UseExtraTube()
        {
            if (!CanAct || !m_Booster.Unlocked || m_Booster.ExtraTubeUsed || !SpendBooster(InventoryItemType.ExtraTube))
            {
                return;
            }

            TubeModel tube = LevelBuilder.CreateExtraTube(m_Board);
            m_Board.AddTube(tube);
            m_Booster.MarkExtraTubeUsed();

            m_Sink.OnExtraTubeAdded(new ExtraTubeAddedMessage(tube.Id));
            AfterBoardChanged();
        }

        public void RefreshBoosters()
        {
            if (!CanAct || m_SpendingBooster)
            {
                return;
            }

            EmitBoosterState();
        }

        // The stock change from the spend must not report a half-applied booster; the caller's own refresh does.
        private bool SpendBooster(InventoryItemType type)
        {
            m_SpendingBooster = true;
            try
            {
                return m_Inventory.TrySpend(type, 1);
            }
            finally
            {
                m_SpendingBooster = false;
            }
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
            int undoStock = m_Inventory.GetAmount(InventoryItemType.Undo);
            int extraStock = m_Inventory.GetAmount(InventoryItemType.ExtraTube);
            bool stockChanged = undoStock != m_ReportedUndoStock || extraStock != m_ReportedExtraStock;
            if (m_Booster.Refresh(m_History.Count) || stockChanged)
            {
                EmitBoosterState();
            }
        }

        private void EmitBoosterState()
        {
            m_Booster.Refresh(m_History.Count);
            m_ReportedUndoStock = m_Inventory.GetAmount(InventoryItemType.Undo);
            m_ReportedExtraStock = m_Inventory.GetAmount(InventoryItemType.ExtraTube);
            m_Sink.OnBoosterStateChanged(new BoosterStateChangedMessage(
                m_Booster.Unlocked, m_ReportedUndoStock, m_ReportedExtraStock, m_Booster.CanUndo, m_Booster.CanExtraTube));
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
