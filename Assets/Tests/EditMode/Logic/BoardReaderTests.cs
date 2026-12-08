using System;
using GhostPalsSort.Logic.Events;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Rules;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class BoardReaderTests
    {
        private BoardReader m_Reader;

        [SetUp]
        public void SetUp()
        {
            m_Reader = new BoardReader();
        }

        private BoardModel Attach(string dsl)
        {
            LevelData level = LevelDataFactory.Parse(dsl);
            BoardModel board = LevelBuilder.Build(level);
            m_Reader.Attach(board, level);
            return board;
        }

        [Test]
        public void TubeCount_BeforeAttach_IsZero()
        {
            Assert.That(m_Reader.TubeCount, Is.EqualTo(0));
        }

        [Test]
        public void ShelfCount_BeforeAttach_IsZero()
        {
            Assert.That(m_Reader.ShelfCount, Is.EqualTo(0));
        }

        [Test]
        public void GetCount_BeforeAttach_ThrowsInvalidOperation()
        {
            Assert.Throws<InvalidOperationException>(() => m_Reader.GetCount(0));
        }

        [Test]
        public void GetKind_BeforeAttach_ThrowsInvalidOperation()
        {
            Assert.Throws<InvalidOperationException>(() => m_Reader.GetKind(0));
        }

        [Test]
        public void GetPal_BeforeAttach_ThrowsInvalidOperation()
        {
            Assert.Throws<InvalidOperationException>(() => m_Reader.GetPal(0, 0));
        }

        [Test]
        public void Attach_NullBoard_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => m_Reader.Attach(null, LevelDataFactory.Parse("T4:R")));
        }

        [Test]
        public void TubeCount_AfterAttach_MatchesBoard()
        {
            Attach("cap=4 T4:RG|R2:");

            Assert.That(m_Reader.TubeCount, Is.EqualTo(2));
        }

        [Test]
        public void GetKindAndCapacity_ReserveTube_ReportsReserveCapacity()
        {
            Attach("cap=4 T4:RG|R2:");

            Assert.That((m_Reader.GetKind(1), m_Reader.GetCapacity(1)), Is.EqualTo((TubeKind.Reserve, 2)));
        }

        [Test]
        public void GetCount_AfterAttach_ReportsStackHeights()
        {
            Attach("cap=4 T4:RG|R2:");

            Assert.That((m_Reader.GetCount(0), m_Reader.GetCount(1)), Is.EqualTo((2, 0)));
        }

        [Test]
        public void GetBoundAndCoverColor_BoundCoveredTube_ReportsBoth()
        {
            Attach("T4@RC(B):RG");

            Assert.That((m_Reader.GetBoundColor(0), m_Reader.GetCoverColor(0)), Is.EqualTo((PalColor.Red, PalColor.Blue)));
        }

        [Test]
        public void GetGiverRemaining_GiverWithQueue_ReportsPalsStillQueued()
        {
            Attach("cap=4 G2:queue=RGB?Y");

            Assert.That(m_Reader.GetGiverRemaining(0), Is.EqualTo(2));
        }

        [Test]
        public void GetTubeXY_AfterAttach_ReportsTubePosition()
        {
            Attach("T4:RG|T4:");

            Assert.That((m_Reader.GetTubeX(1), m_Reader.GetTubeY(1)), Is.EqualTo((1.5f, 0f)));
        }

        [Test]
        public void GetPal_HiddenPal_ReadsAsHidden()
        {
            Attach("T4:?RG|T4:");

            Assert.That(m_Reader.GetPal(0, 0).Color, Is.EqualTo(PalColor.Hidden));
        }

        [Test]
        public void GetPal_HiddenPal_KeepsPalId()
        {
            BoardModel board = Attach("T4:?RG|T4:");

            Assert.That(m_Reader.GetPal(0, 0).PalId, Is.EqualTo(board.GetTube(0).PeekAt(0).PalId));
        }

        [Test]
        public void GetPal_VisiblePal_ShowsTrueColor()
        {
            Attach("T4:?RG|T4:");

            Assert.That(m_Reader.GetPal(0, 1).Color, Is.EqualTo(PalColor.Green));
        }

        [Test]
        public void GetPal_VisiblePalInCoveredTube_ReadsAsHidden()
        {
            Attach("T4C(B):RG|T4:B");

            Assert.That(m_Reader.GetPal(0, 1).Color, Is.EqualTo(PalColor.Hidden));
        }

        [Test]
        public void GetPal_AfterCoverOpens_ShowsTrueColor()
        {
            BoardModel board = Attach("T4C(B):RG|T4:B");
            board.GetTube(0).Uncover();

            Assert.That(m_Reader.GetPal(0, 1).Color, Is.EqualTo(PalColor.Green));
        }

        [Test]
        public void IsLocked_AfterLockingMove_ReportsLocked()
        {
            BoardModel board = Attach("T4:RRR|T4:BR");

            MoveExecutor.Apply(board, 1, 0, NullGameEventSink.Instance);

            Assert.That(m_Reader.IsLocked(0), Is.True);
        }

        [Test]
        public void IsClosed_ClosedGiver_ReportsClosed()
        {
            BoardModel board = Attach("cap=4 G1:queue=R");
            board.GetTube(0).Close();

            Assert.That(m_Reader.IsClosed(0), Is.True);
        }

        [Test]
        public void Attach_SecondBoard_ReflectsNewBoard()
        {
            Attach("T4:RG|T4:");

            Attach("T4:R|T4:|T4:");

            Assert.That(m_Reader.TubeCount, Is.EqualTo(3));
        }
    }
}
