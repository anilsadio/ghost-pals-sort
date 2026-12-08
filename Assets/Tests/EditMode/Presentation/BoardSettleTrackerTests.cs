using System.Collections.Generic;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Presentation.Board;
using GhostPalsSort.Presentation.Pal;
using NUnit.Framework;

namespace GhostPalsSort.Presentation.Tests
{
    [TestFixture]
    public sealed class BoardSettleTrackerTests
    {
        private BoardSettleTracker m_Tracker;
        private List<PalColor> m_Revealed;

        [SetUp]
        public void SetUp()
        {
            m_Tracker = new BoardSettleTracker(8, 8);
            m_Revealed = new List<PalColor>();
        }

        // Travel / settle

        [Test]
        public void NewTracker_IsAllSettled()
        {
            Assert.That(m_Tracker.AllSettled, Is.True);
        }

        [Test]
        public void BeginTravel_UntilSettled_NotAllSettled()
        {
            m_Tracker.BeginTravel(0, 1);

            Assert.That(m_Tracker.AllSettled, Is.False);
        }

        [Test]
        public void Settle_LastTraveler_AllSettled()
        {
            m_Tracker.BeginTravel(0, 1);
            m_Tracker.BeginTravel(0, 1);

            m_Tracker.Settle(0, 1);
            bool afterFirst = m_Tracker.AllSettled;
            m_Tracker.Settle(0, 1);

            Assert.That((afterFirst, m_Tracker.AllSettled), Is.EqualTo((false, true)));
        }

        [Test]
        public void Settle_WithoutTravel_IsIgnored()
        {
            bool lockReady = m_Tracker.Settle(0, 1);

            Assert.That((lockReady, m_Tracker.AllSettled), Is.EqualTo((false, true)));
        }

        // Locks

        [Test]
        public void RequestLock_NothingArriving_StartsNow()
        {
            Assert.That(m_Tracker.RequestLock(2), Is.True);
        }

        [Test]
        public void RequestLock_WhilePalsArrive_WaitsForLastArrival()
        {
            m_Tracker.BeginTravel(0, 2);
            m_Tracker.BeginTravel(1, 2);

            bool startNow = m_Tracker.RequestLock(2);
            bool afterFirst = m_Tracker.Settle(0, 2);
            bool afterLast = m_Tracker.Settle(1, 2);

            Assert.That((startNow, afterFirst, afterLast), Is.EqualTo((false, false, true)));
        }

        [Test]
        public void Settle_LockReadyReportedOnce()
        {
            m_Tracker.BeginTravel(0, 2);
            m_Tracker.RequestLock(2);
            m_Tracker.Settle(0, 2);
            m_Tracker.BeginTravel(0, 2);

            Assert.That(m_Tracker.Settle(0, 2), Is.False);
        }

        [Test]
        public void Settle_IntoOtherTube_DoesNotReleaseLock()
        {
            m_Tracker.BeginTravel(0, 2);
            m_Tracker.BeginTravel(0, 3);
            m_Tracker.RequestLock(2);

            Assert.That(m_Tracker.Settle(0, 3), Is.False);
        }

        // Reveals

        [Test]
        public void IsRevealBlocked_QuietTube_False()
        {
            Assert.That(m_Tracker.IsRevealBlocked(0), Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void IsRevealBlocked_DepartingOrArriving_True(int tubeId)
        {
            m_Tracker.BeginTravel(0, 1);

            Assert.That(m_Tracker.IsRevealBlocked(tubeId), Is.True);
        }

        [Test]
        public void IsRevealBlocked_CoverQueued_True()
        {
            m_Tracker.QueueCover(4);

            Assert.That(m_Tracker.IsRevealBlocked(4), Is.True);
        }

        [Test]
        public void DrainReveals_BlockedTube_KeepsReveals()
        {
            m_Tracker.BeginTravel(0, 1);
            m_Tracker.QueueReveal(0, null, PalColor.Red);

            m_Tracker.DrainReveals(0, OnReveal);

            Assert.That(m_Revealed, Is.Empty);
        }

        [Test]
        public void DrainReveals_AfterSettle_HandsOnlyThatTubesReveals()
        {
            m_Tracker.BeginTravel(0, 1);
            m_Tracker.QueueReveal(0, null, PalColor.Red);
            m_Tracker.QueueReveal(0, null, PalColor.Blue);
            m_Tracker.QueueReveal(3, null, PalColor.Green);
            m_Tracker.Settle(0, 1);

            m_Tracker.DrainReveals(0, OnReveal);

            Assert.That(m_Revealed, Is.EquivalentTo(new[] { PalColor.Red, PalColor.Blue }));
        }

        [Test]
        public void DrainReveals_Twice_HandsEachRevealOnce()
        {
            m_Tracker.QueueReveal(0, null, PalColor.Red);

            m_Tracker.DrainReveals(0, OnReveal);
            m_Tracker.DrainReveals(0, OnReveal);

            Assert.That(m_Revealed.Count, Is.EqualTo(1));
        }

        // Covers

        [Test]
        public void TryDequeueCover_Idle_ReturnsCoversInOrder()
        {
            m_Tracker.QueueCover(4);
            m_Tracker.QueueCover(2);

            m_Tracker.TryDequeueCover(out int first);
            m_Tracker.TryDequeueCover(out int second);

            Assert.That((first, second, m_Tracker.TryDequeueCover(out _)), Is.EqualTo((4, 2, false)));
        }

        [Test]
        public void TryDequeueCover_CompletionRunning_Waits()
        {
            m_Tracker.QueueCover(4);
            m_Tracker.CompletionStarted();

            bool whileRunning = m_Tracker.TryDequeueCover(out _);
            m_Tracker.CompletionFinished();

            Assert.That((whileRunning, m_Tracker.TryDequeueCover(out _)), Is.EqualTo((false, true)));
        }

        [Test]
        public void TryDequeueCover_LockPending_Waits()
        {
            m_Tracker.BeginTravel(0, 2);
            m_Tracker.RequestLock(2);
            m_Tracker.QueueCover(4);

            Assert.That(m_Tracker.TryDequeueCover(out _), Is.False);
        }

        // Win gate

        [Test]
        public void TryConsumeWinDone_NotWon_False()
        {
            Assert.That(m_Tracker.TryConsumeWinDone(), Is.False);
        }

        [Test]
        public void TryConsumeWinDone_WonAndIdle_TrueOnce()
        {
            m_Tracker.MarkWon();

            Assert.That((m_Tracker.TryConsumeWinDone(), m_Tracker.TryConsumeWinDone()), Is.EqualTo((true, false)));
        }

        [Test]
        public void TryConsumeWinDone_CompletionRunning_WaitsForIt()
        {
            m_Tracker.CompletionStarted();
            m_Tracker.MarkWon();

            bool whileRunning = m_Tracker.TryConsumeWinDone();
            m_Tracker.CompletionFinished();

            Assert.That((whileRunning, m_Tracker.TryConsumeWinDone()), Is.EqualTo((false, true)));
        }

        [Test]
        public void CompletionFinished_WithoutStart_DoesNotGoNegative()
        {
            m_Tracker.CompletionFinished();
            m_Tracker.CompletionStarted();
            m_Tracker.MarkWon();

            Assert.That(m_Tracker.TryConsumeWinDone(), Is.False);
        }

        // Reset

        [Test]
        public void Reset_ClearsTravelLocksRevealsCoversAndWin()
        {
            m_Tracker.BeginTravel(0, 1);
            m_Tracker.RequestLock(1);
            m_Tracker.QueueReveal(2, null, PalColor.Red);
            m_Tracker.QueueCover(3);
            m_Tracker.CompletionStarted();
            m_Tracker.MarkWon();

            m_Tracker.Reset();
            m_Tracker.DrainReveals(2, OnReveal);

            Assert.That(
                (m_Tracker.AllSettled, m_Tracker.RequestLock(1), m_Revealed.Count, m_Tracker.TryDequeueCover(out _), m_Tracker.TryConsumeWinDone()),
                Is.EqualTo((true, true, 0, false, false)));
        }

        private void OnReveal(PalView pal, PalColor color)
        {
            m_Revealed.Add(color);
        }
    }
}
