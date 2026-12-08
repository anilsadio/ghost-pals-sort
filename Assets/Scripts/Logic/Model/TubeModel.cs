using System;
using GhostPalsSort.Logic.Rules.Tube;

namespace GhostPalsSort.Logic.Model
{
    internal sealed class TubeModel
    {
        private readonly Pal[] m_Stack;

        public TubeModel(int id, TubeData data, TubeRules rules)
        {
            if (data.Capacity <= 0)
            {
                throw new ArgumentException("Capacity must be positive", nameof(data));
            }

            Id = id;
            Kind = data.Kind;
            Capacity = data.Capacity;
            BoundColor = data.BoundColor;
            CoverColor = data.CoverColor;
            IsCovered = data.CoverColor != PalColor.None;
            Access = rules.Access;
            Lock = rules.Lock;
            Supply = rules.Supply;
            Feed = data.Kind == TubeKind.Giver ? new GiverFeed(data.GiverQueue.Count) : null;
            m_Stack = new Pal[data.Capacity];
        }

        private TubeModel(TubeModel source)
        {
            Id = source.Id;
            Kind = source.Kind;
            Capacity = source.Capacity;
            BoundColor = source.BoundColor;
            CoverColor = source.CoverColor;
            Access = source.Access;
            Lock = source.Lock;
            Supply = source.Supply;
            Feed = source.Feed?.Clone();
            m_Stack = new Pal[source.Capacity];
            CopyStateFrom(source);
        }

        public int Id { get; }
        public TubeKind Kind { get; }
        public int Capacity { get; }
        public PalColor BoundColor { get; }
        public PalColor CoverColor { get; }
        public IAccessRule Access { get; }
        public ILockRule Lock { get; }
        public ISupplyRule Supply { get; }

        // Null unless this tube is a giver.
        public GiverFeed Feed { get; }

        public int Count { get; private set; }
        public bool IsCovered { get; private set; }
        public bool IsLocked { get; private set; }

        public bool IsClosed => Feed != null && Feed.IsClosed;
        public int GiverRemaining => Feed == null ? 0 : Feed.Remaining;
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
            IsCovered = source.IsCovered;
            IsLocked = source.IsLocked;
            if (Feed != null)
            {
                Feed.CopyStateFrom(source.Feed);
            }
        }

        public Pal PeekAt(int slot)
        {
            if (slot < 0 || slot >= Count)
            {
                throw new ArgumentOutOfRangeException(nameof(slot));
            }

            return m_Stack[slot];
        }

        // True colors, hidden Pals included: lock rules judge the real contents.
        public bool HoldsOnly(PalColor color)
        {
            for (int slot = 0; slot < Count; slot++)
            {
                if (m_Stack[slot].Color != color)
                {
                    return false;
                }
            }

            return true;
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

        internal Pal RevealAt(int slot)
        {
            Pal revealed = PeekAt(slot).WithRevealed();
            m_Stack[slot] = revealed;
            return revealed;
        }

        internal void Uncover()
        {
            IsCovered = false;
        }

        internal void Close()
        {
            if (Feed == null)
            {
                throw new InvalidOperationException("Only a giver tube closes");
            }

            Feed.Close();
        }

        internal void MarkLocked()
        {
            IsLocked = true;
        }
    }
}
