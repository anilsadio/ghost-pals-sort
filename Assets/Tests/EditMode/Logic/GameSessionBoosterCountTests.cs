using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Services;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    // The booster message reports the player's stock; CanUndo / CanExtraTube report whether the action applies now.
    [TestFixture]
    public sealed class GameSessionBoosterCountTests : GameSessionFixture
    {
        private const string k_LockLevel = "T2:RG|T2:GR|T2:";
        private const string k_OpenLevel = "T4:RG|T4:|T4:";

        private BoosterStateChangedMessage Booster => m_Sink.Last<BoosterStateChangedMessage>();

        [Test]
        public void Start_ReportsTheStockAndNothingToUndo()
        {
            Start(k_OpenLevel);

            Assert.That(
                (Booster.UndoCount, Booster.ExtraTubesLeft, Booster.CanUndo, Booster.CanExtraTube),
                Is.EqualTo((5, 3, false, true)));
        }

        [Test]
        public void Start_BoostersLocked_ReportsStockButNoActions()
        {
            m_Session.Start(LevelDataFactory.Parse(k_OpenLevel), 0, false);

            Assert.That(
                (Booster.Unlocked, Booster.UndoCount, Booster.ExtraTubesLeft, Booster.CanUndo, Booster.CanExtraTube),
                Is.EqualTo((false, 5, 3, false, false)));
        }

        [Test]
        public void Move_EnablesUndoWithoutSpending()
        {
            Start(k_OpenLevel);

            Taps(0, 1);

            Assert.That((Booster.UndoCount, Booster.CanUndo), Is.EqualTo((5, true)));
        }

        [Test]
        public void Undo_SpendsOneUndo()
        {
            Start(k_OpenLevel);
            Taps(0, 1);

            m_Session.Undo();

            Assert.That(
                (m_Inventory.GetAmount(InventoryItemType.Undo), Booster.UndoCount, Booster.CanUndo),
                Is.EqualTo((4, 4, false)));
        }

        [Test]
        public void Undo_NothingToUndo_SpendsNothing()
        {
            Start(k_OpenLevel);

            m_Session.Undo();

            Assert.That(m_Inventory.GetAmount(InventoryItemType.Undo), Is.EqualTo(5));
        }

        [Test]
        public void Undo_NoStock_DoesNothing()
        {
            Start(k_OpenLevel);
            Taps(0, 1);
            m_Inventory.Set(InventoryItemType.Undo, 0);
            m_Sink.Clear();

            m_Session.Undo();

            Assert.That((m_Sink.Count, m_Session.Board.GetCount(0)), Is.EqualTo((0, 1)));
        }

        [Test]
        public void IrreversibleMove_KeepsStockButClearsUndo()
        {
            Start(k_LockLevel);

            Taps(0, 2, 1, 0);

            Assert.That((Booster.UndoCount, Booster.CanUndo), Is.EqualTo((5, false)));
        }

        [Test]
        public void UseExtraTube_SpendsOneExtraTube()
        {
            Start(k_OpenLevel);

            m_Session.UseExtraTube();

            Assert.That(
                (m_Inventory.GetAmount(InventoryItemType.ExtraTube), Booster.ExtraTubesLeft, Booster.CanExtraTube),
                Is.EqualTo((2, 2, false)));
        }

        [Test]
        public void UseExtraTube_Twice_SpendsOnlyOnce()
        {
            Start(k_OpenLevel);

            m_Session.UseExtraTube();
            m_Session.UseExtraTube();

            Assert.That(m_Inventory.GetAmount(InventoryItemType.ExtraTube), Is.EqualTo(2));
        }

        [Test]
        public void UseExtraTube_NoStock_AddsNoTube()
        {
            Start(k_OpenLevel);
            m_Inventory.Set(InventoryItemType.ExtraTube, 0);
            int tubesBefore = m_Session.Board.TubeCount;

            m_Session.UseExtraTube();

            Assert.That((m_Session.Board.TubeCount, Booster.CanExtraTube), Is.EqualTo((tubesBefore, true)));
        }

        [Test]
        public void UseExtraTube_BoostersLocked_SpendsNothing()
        {
            m_Session.Start(LevelDataFactory.Parse(k_OpenLevel), 0, false);

            m_Session.UseExtraTube();

            Assert.That(m_Inventory.GetAmount(InventoryItemType.ExtraTube), Is.EqualTo(3));
        }

        [Test]
        public void Restart_KeepsSpentStockAndResetsTheLevelState()
        {
            Start(k_OpenLevel);
            Taps(0, 1);
            m_Session.UseExtraTube();

            Start(k_OpenLevel);

            Assert.That(
                (Booster.UndoCount, Booster.ExtraTubesLeft, Booster.CanUndo, Booster.CanExtraTube),
                Is.EqualTo((5, 2, false, true)));
        }

        [Test]
        public void RefreshBoosters_StockChangedOutsideAMove_EmitsTheNewStock()
        {
            Start(k_OpenLevel);
            m_Sink.Clear();
            m_Inventory.Set(InventoryItemType.Undo, 9);

            m_Session.RefreshBoosters();

            Assert.That(Booster.UndoCount, Is.EqualTo(9));
        }

        [Test]
        public void RefreshBoosters_BeforeStart_EmitsNothing()
        {
            m_Session.RefreshBoosters();

            Assert.That(m_Sink.Count, Is.EqualTo(0));
        }

        [Test]
        public void Start_ReportsTheLevelDifficulty()
        {
            LevelData level = LevelDataFactory.Parse(k_OpenLevel) with { Difficulty = LevelDifficulty.SuperHard };

            m_Session.Start(level, 0, true);

            Assert.That(m_Sink.Last<LevelStartedMessage>().Difficulty, Is.EqualTo(LevelDifficulty.SuperHard));
        }

        [Test]
        public void Start_DefaultLevel_IsNormal()
        {
            Start(k_OpenLevel);

            Assert.That(m_Sink.Last<LevelStartedMessage>().Difficulty, Is.EqualTo(LevelDifficulty.Normal));
        }
    }
}
