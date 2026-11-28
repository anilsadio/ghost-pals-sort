using System;
using GhostPalsSort.Logic.Undo;
using NUnit.Framework;

namespace GhostPalsSort.Logic.Tests
{
    [TestFixture]
    public sealed class UndoHistoryTests
    {
        private UndoHistory m_History;

        [SetUp]
        public void SetUp()
        {
            m_History = new UndoHistory();
        }

        [Test]
        public void Count_NewHistory_IsZero()
        {
            Assert.That(m_History.Count, Is.EqualTo(0));
        }

        [Test]
        public void Constructor_NonPositiveCapacity_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => new UndoHistory(0));
        }

        [Test]
        public void Push_OneRecord_IncrementsCount()
        {
            m_History.Push(new MoveRecord(0, 1, 2));

            Assert.That(m_History.Count, Is.EqualTo(1));
        }

        [Test]
        public void TryPop_AfterPush_ReturnsTrue()
        {
            m_History.Push(new MoveRecord(0, 1, 2));

            Assert.That(m_History.TryPop(out _), Is.True);
        }

        [Test]
        public void TryPop_AfterPush_ReturnsPushedRecord()
        {
            m_History.Push(new MoveRecord(3, 4, 2));

            m_History.TryPop(out MoveRecord record);

            Assert.That((record.From, record.To, record.Count), Is.EqualTo((3, 4, 2)));
        }

        [Test]
        public void TryPop_TwoRecords_ReturnsMostRecentFirst()
        {
            m_History.Push(new MoveRecord(0, 1, 1));
            m_History.Push(new MoveRecord(5, 6, 1));

            m_History.TryPop(out MoveRecord record);

            Assert.That(record.From, Is.EqualTo(5));
        }

        [Test]
        public void TryPop_AfterPop_DecrementsCount()
        {
            m_History.Push(new MoveRecord(0, 1, 1));
            m_History.Push(new MoveRecord(1, 2, 1));

            m_History.TryPop(out _);

            Assert.That(m_History.Count, Is.EqualTo(1));
        }

        [Test]
        public void TryPop_EmptyHistory_ReturnsFalse()
        {
            Assert.That(m_History.TryPop(out _), Is.False);
        }

        [Test]
        public void TryPop_EmptyHistory_KeepsCountAtZero()
        {
            m_History.TryPop(out _);

            Assert.That(m_History.Count, Is.EqualTo(0));
        }

        [Test]
        public void Clear_WithRecords_ResetsCountToZero()
        {
            m_History.Push(new MoveRecord(0, 1, 1));
            m_History.Push(new MoveRecord(1, 2, 1));

            m_History.Clear();

            Assert.That(m_History.Count, Is.EqualTo(0));
        }

        [Test]
        public void TryPop_AfterClear_ReturnsFalse()
        {
            m_History.Push(new MoveRecord(0, 1, 1));
            m_History.Clear();

            Assert.That(m_History.TryPop(out _), Is.False);
        }

        [Test]
        public void Push_AfterClear_WorksAgain()
        {
            m_History.Push(new MoveRecord(0, 1, 1));
            m_History.Clear();

            m_History.Push(new MoveRecord(7, 8, 1));

            m_History.TryPop(out MoveRecord record);
            Assert.That(record.From, Is.EqualTo(7));
        }

        [Test]
        public void Push_BeyondDefaultCapacity_KeepsAllRecords()
        {
            const int k_Total = 300;

            for (int index = 0; index < k_Total; index++)
            {
                m_History.Push(new MoveRecord(index, index + 1, 1));
            }

            Assert.That(m_History.Count, Is.EqualTo(k_Total));
        }

        [Test]
        public void TryPop_AfterGrowth_ReturnsRecordsInReverseOrder()
        {
            const int k_Total = 300;
            for (int index = 0; index < k_Total; index++)
            {
                m_History.Push(new MoveRecord(index, index + 1, 1));
            }

            var popped = new int[k_Total];
            for (int index = 0; index < k_Total; index++)
            {
                m_History.TryPop(out MoveRecord record);
                popped[index] = record.From;
            }

            Assert.That(popped[0] == k_Total - 1 && popped[k_Total - 1] == 0 && popped[k_Total - 2] == 1, Is.True);
        }

        [Test]
        public void Push_BeyondSmallCapacity_GrowsAndKeepsOldest()
        {
            var history = new UndoHistory(1);
            history.Push(new MoveRecord(1, 2, 1));
            history.Push(new MoveRecord(3, 4, 1));
            history.Push(new MoveRecord(5, 6, 1));

            history.TryPop(out _);
            history.TryPop(out _);
            history.TryPop(out MoveRecord oldest);

            Assert.That(oldest.From, Is.EqualTo(1));
        }
    }
}
