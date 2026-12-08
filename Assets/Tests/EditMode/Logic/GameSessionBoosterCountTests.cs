using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class GameSessionBoosterCountTests : GameSessionFixture
    {
        private const string k_LockLevel = "T2:RG|T2:GR|T2:";

        private BoosterStateChangedMessage Booster => m_Sink.Last<BoosterStateChangedMessage>();

        [Test]
        public void Start_ReportsNoUndoAndOneExtraTube()
        {
            Start("T4:RG|T4:|T4:");

            Assert.That((Booster.UndoCount, Booster.ExtraTubesLeft), Is.EqualTo((0, 1)));
        }

        [Test]
        public void Start_BoostersLocked_ReportsNoExtraTube()
        {
            m_Session.Start(LevelDataFactory.Parse("T4:RG|T4:|T4:"), 0, false);

            Assert.That(Booster.ExtraTubesLeft, Is.EqualTo(0));
        }

        [Test]
        public void Move_ReportsOneUndo()
        {
            Start("T4:RG|T4:|T4:");

            Taps(0, 1);

            Assert.That(Booster.UndoCount, Is.EqualTo(1));
        }

        [Test]
        public void SecondMove_ReportsTwoUndos()
        {
            Start("T4:RGB|T4:|T4:");

            Taps(0, 1, 0, 2);

            Assert.That(Booster.UndoCount, Is.EqualTo(2));
        }

        [Test]
        public void Undo_ReportsZeroUndos()
        {
            Start("T4:RG|T4:|T4:");
            Taps(0, 1);

            m_Session.Undo();

            Assert.That(Booster.UndoCount, Is.EqualTo(0));
        }

        [Test]
        public void IrreversibleMove_ResetsUndoCount()
        {
            Start(k_LockLevel);

            Taps(0, 2, 1, 0);

            Assert.That(Booster.UndoCount, Is.EqualTo(0));
        }

        [Test]
        public void UseExtraTube_ReportsNoneLeft()
        {
            Start("T4:RG|T4:|T4:");

            m_Session.UseExtraTube();

            Assert.That(Booster.ExtraTubesLeft, Is.EqualTo(0));
        }

        [Test]
        public void Restart_ResetsCounts()
        {
            Start("T4:RG|T4:|T4:");
            Taps(0, 1);
            m_Session.UseExtraTube();

            Start("T4:RG|T4:|T4:");

            Assert.That((Booster.UndoCount, Booster.ExtraTubesLeft), Is.EqualTo((0, 1)));
        }

        [Test]
        public void Start_ReportsTheLevelDifficulty()
        {
            LevelData level = LevelDataFactory.Parse("T4:RG|T4:|T4:") with { Difficulty = LevelDifficulty.SuperHard };

            m_Session.Start(level, 0, true);

            Assert.That(m_Sink.Last<LevelStartedMessage>().Difficulty, Is.EqualTo(LevelDifficulty.SuperHard));
        }

        [Test]
        public void Start_DefaultLevel_IsNormal()
        {
            Start("T4:RG|T4:|T4:");

            Assert.That(m_Sink.Last<LevelStartedMessage>().Difficulty, Is.EqualTo(LevelDifficulty.Normal));
        }
    }
}
