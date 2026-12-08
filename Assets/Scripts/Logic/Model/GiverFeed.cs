using System;

namespace GhostPalsSort.Logic.Model
{
    // The Pals a giver still holds behind its arch, in the order it hands them out. Only giver tubes carry one.
    internal sealed class GiverFeed
    {
        private readonly Pal[] m_Queue;

        public GiverFeed(int length)
        {
            if (length < 0)
            {
                throw new ArgumentException("Queue length must not be negative", nameof(length));
            }

            m_Queue = new Pal[length];
        }

        // The queued Pals never change after the build, so a clone shares them and copies only the progress.
        private GiverFeed(GiverFeed source)
        {
            m_Queue = source.m_Queue;
            CopyStateFrom(source);
        }

        public int Length => m_Queue.Length;
        public int Head { get; private set; }
        public bool IsClosed { get; private set; }
        public int Remaining => m_Queue.Length - Head;

        public GiverFeed Clone()
        {
            return new GiverFeed(this);
        }

        public void CopyStateFrom(GiverFeed source)
        {
            Head = source.Head;
            IsClosed = source.IsClosed;
        }

        public Pal At(int index)
        {
            if (index < 0 || index >= m_Queue.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return m_Queue[index];
        }

        public void SetAt(int index, Pal pal)
        {
            if (index < 0 || index >= m_Queue.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            m_Queue[index] = pal;
        }

        public Pal Dequeue()
        {
            if (Head >= m_Queue.Length)
            {
                throw new InvalidOperationException("Giver queue is empty");
            }

            Pal pal = m_Queue[Head];
            Head++;
            return pal;
        }

        public void Close()
        {
            IsClosed = true;
        }
    }
}
