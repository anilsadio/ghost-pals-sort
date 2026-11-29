using System;
using GhostPalsSort.Logic.Rules.Tube;

namespace GhostPalsSort.Logic.Model
{
    public sealed class TubeModel
    {
        private readonly Pal[] m_Stack;
        private readonly Pal[] m_Queue;

        public TubeModel(
            int id,
            TubeKind kind,
            int capacity,
            float x,
            float y,
            PalColor boundColor,
            PalColor coverColor,
            int giverVisibleSlots,
            int queueLength,
            TubeRules rules)
        {
            if (capacity <= 0)
            {
                throw new ArgumentException("Capacity must be positive", nameof(capacity));
            }

            if (queueLength < 0)
            {
                throw new ArgumentException("Queue length must not be negative", nameof(queueLength));
            }

            Id = id;
            Kind = kind;
            Capacity = capacity;
            X = x;
            Y = y;
            BoundColor = boundColor;
            CoverColor = coverColor;
            IsCovered = coverColor != PalColor.None;
            VisibleSlots = giverVisibleSlots;
            QueueLength = queueLength;
            Access = rules.Access;
            Lock = rules.Lock;
            Supply = rules.Supply;
            m_Stack = new Pal[capacity];
            m_Queue = new Pal[queueLength];
        }

        private TubeModel(TubeModel source)
        {
            Id = source.Id;
            Kind = source.Kind;
            Capacity = source.Capacity;
            X = source.X;
            Y = source.Y;
            BoundColor = source.BoundColor;
            CoverColor = source.CoverColor;
            VisibleSlots = source.VisibleSlots;
            QueueLength = source.QueueLength;
            Access = source.Access;
            Lock = source.Lock;
            Supply = source.Supply;
            m_Stack = new Pal[source.Capacity];
            m_Queue = source.m_Queue;
            CopyStateFrom(source);
        }

        public int Id { get; }
        public TubeKind Kind { get; }
        public int Capacity { get; }
        public float X { get; }
        public float Y { get; }
        public PalColor BoundColor { get; }
        public PalColor CoverColor { get; }
        public int VisibleSlots { get; }
        public int QueueLength { get; }
        public IAccessRule Access { get; }
        public ILockRule Lock { get; }
        public ISupplyRule Supply { get; }

        public int Count { get; private set; }
        public int QueueHead { get; private set; }
        public bool IsCovered { get; internal set; }
        public bool IsLocked { get; internal set; }
        public bool IsClosed { get; internal set; }

        public int GiverRemaining => QueueLength - QueueHead;
        public bool IsEmpty => Count == 0;
        public Pal Top => m_Stack[Count - 1];

        internal TubeModel Clone()
        {
            return new TubeModel(this);
        }

        internal void CopyStateFrom(TubeModel source)
        {
            Array.Copy(source.m_Stack, m_Stack, source.Count);
            Count = source.Count;
            QueueHead = source.QueueHead;
            IsCovered = source.IsCovered;
            IsLocked = source.IsLocked;
            IsClosed = source.IsClosed;
        }

        public Pal PeekAt(int slot)
        {
            if (slot < 0 || slot >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }

            return m_Stack[slot];
        }

        public Pal QueueAt(int index)
        {
            if (index < 0 || index >= QueueLength)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return m_Queue[index];
        }

        internal void Push(Pal pal)
        {
            if (Count >= Capacity)
            {
                throw new InvalidOperationException("Tube is full");
            }

            m_Stack[Count] = pal;
            Count++;
        }

        internal Pal Pop()
        {
            if (Count == 0)
            {
                throw new InvalidOperationException("Tube is empty");
            }

            Count--;
            return m_Stack[Count];
        }

        internal void SetAt(int slot, Pal pal)
        {
            if (slot < 0 || slot >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }

            m_Stack[slot] = pal;
        }

        internal void SetQueueAt(int index, Pal pal)
        {
            if (index < 0 || index >= QueueLength)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            m_Queue[index] = pal;
        }

        internal Pal DequeueGiverPal()
        {
            if (QueueHead >= QueueLength)
            {
                throw new InvalidOperationException("Giver queue is empty");
            }

            Pal pal = m_Queue[QueueHead];
            QueueHead++;
            return pal;
        }

        internal void RewindGiverQueue()
        {
            if (QueueHead == 0)
            {
                throw new InvalidOperationException("Giver queue is at its start");
            }

            QueueHead--;
        }
    }
}
