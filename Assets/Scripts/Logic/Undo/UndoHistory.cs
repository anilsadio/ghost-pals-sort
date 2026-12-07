using System;

namespace GhostPalsSort.Logic.Undo
{
    internal sealed class UndoHistory
    {
        private const int k_DefaultCapacity = 256;

        private MoveRecord[] m_Records;

        public UndoHistory() : this(k_DefaultCapacity)
        {
        }

        public UndoHistory(int capacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentException("Capacity must be positive", nameof(capacity));
            }

            m_Records = new MoveRecord[capacity];
        }

        public int Count { get; private set; }

        public void Push(MoveRecord record)
        {
            if (Count == m_Records.Length)
            {
                Array.Resize(ref m_Records, m_Records.Length * 2);
            }

            m_Records[Count] = record;
            Count++;
        }

        public bool TryPop(out MoveRecord record)
        {
            if (Count == 0)
            {
                record = default;
                return false;
            }

            Count--;
            record = m_Records[Count];
            return true;
        }

        public void Clear()
        {
            Count = 0;
        }
    }
}
