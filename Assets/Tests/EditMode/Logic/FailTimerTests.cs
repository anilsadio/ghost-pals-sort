using System;
using GhostPalsSort.Logic.Flow;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class FailTimerTests
    {
        private const float k_Duration = 5f;

        private FailTimer m_Timer;

        [SetUp]
        public void SetUp()
        {
            m_Timer = new FailTimer();
        }

        [Test]
        public void New_Timer_IsNotRunning()
        {
            Assert.That(m_Timer.IsRunning, Is.False);
        }

        [Test]
        public void Begin_ValidDuration_StartsRunning()
        {
            m_Timer.Begin(k_Duration);

            Assert.That(m_Timer.IsRunning, Is.True);
        }

        [Test]
        public void Begin_ValidDuration_SetsRemaining()
        {
            m_Timer.Begin(k_Duration);

            Assert.That(m_Timer.Remaining, Is.EqualTo(k_Duration));
        }

        [Test]
        public void Begin_ZeroSeconds_ElapsesOnFirstTick()
        {
            m_Timer.Begin(0f);

            Assert.That(m_Timer.Tick(0.016f), Is.True);
        }

        [Test]
        public void Begin_NegativeSeconds_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => m_Timer.Begin(-1f));
        }

        [Test]
        public void Begin_WhileRunning_RestartsCountdown()
        {
            m_Timer.Begin(k_Duration);
            m_Timer.Tick(2f);

            m_Timer.Begin(k_Duration);

            Assert.That(m_Timer.Remaining, Is.EqualTo(k_Duration));
        }

        [Test]
        public void Tick_BeforeElapsed_ReturnsFalse()
        {
            m_Timer.Begin(k_Duration);

            Assert.That(m_Timer.Tick(1f), Is.False);
        }

        [Test]
        public void Tick_BeforeElapsed_ReducesRemaining()
        {
            m_Timer.Begin(k_Duration);

            m_Timer.Tick(1.5f);

            Assert.That(m_Timer.Remaining, Is.EqualTo(3.5f).Within(0.0001f));
        }

        [Test]
        public void Tick_ReachingExactlyZero_ReturnsTrue()
        {
            m_Timer.Begin(k_Duration);

            Assert.That(m_Timer.Tick(k_Duration), Is.True);
        }

        [Test]
        public void Tick_Overshoot_ReturnsTrue()
        {
            m_Timer.Begin(k_Duration);

            Assert.That(m_Timer.Tick(k_Duration + 3f), Is.True);
        }

        [Test]
        public void Tick_Overshoot_ClampsRemainingToZero()
        {
            m_Timer.Begin(k_Duration);

            m_Timer.Tick(k_Duration + 3f);

            Assert.That(m_Timer.Remaining, Is.EqualTo(0f));
        }

        [Test]
        public void Tick_AfterElapsing_StopsRunning()
        {
            m_Timer.Begin(k_Duration);

            m_Timer.Tick(k_Duration);

            Assert.That(m_Timer.IsRunning, Is.False);
        }

        [Test]
        public void Tick_AfterElapsed_DoesNotElapseAgain()
        {
            m_Timer.Begin(k_Duration);
            m_Timer.Tick(k_Duration);

            Assert.That(m_Timer.Tick(1f), Is.False);
        }

        [Test]
        public void Tick_NeverBegun_ReturnsFalse()
        {
            Assert.That(m_Timer.Tick(10f), Is.False);
        }

        [Test]
        public void Cancel_WhileRunning_StopsTimer()
        {
            m_Timer.Begin(k_Duration);

            m_Timer.Cancel();

            Assert.That(m_Timer.IsRunning, Is.False);
        }

        [Test]
        public void Cancel_WhileRunning_ZeroesRemaining()
        {
            m_Timer.Begin(k_Duration);

            m_Timer.Cancel();

            Assert.That(m_Timer.Remaining, Is.EqualTo(0f));
        }

        [Test]
        public void Tick_AfterCancel_ReturnsFalse()
        {
            m_Timer.Begin(k_Duration);
            m_Timer.Cancel();

            Assert.That(m_Timer.Tick(k_Duration * 2f), Is.False);
        }

        [Test]
        public void Begin_AfterElapsed_CanElapseAgain()
        {
            m_Timer.Begin(k_Duration);
            m_Timer.Tick(k_Duration);
            m_Timer.Begin(k_Duration);

            Assert.That(m_Timer.Tick(k_Duration), Is.True);
        }
    }
}
