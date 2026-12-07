using System;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Session
{
    // Proxy: one stable reader across restarts, pointed at the current board by the session.
    public sealed class BoardReader : IBoardReader
    {
        private BoardModel m_Board;

        internal BoardReader()
        {
        }

        public int TubeCount => m_Board == null ? 0 : m_Board.TubeCount;
        public int ShelfCount => m_Board == null ? 0 : m_Board.Shelves.Count;

        internal void Attach(BoardModel board)
        {
            m_Board = board ?? throw new ArgumentNullException(nameof(board));
        }

        public TubeKind GetKind(int tubeId)
        {
            return Tube(tubeId).Kind;
        }

        public int GetCapacity(int tubeId)
        {
            return Tube(tubeId).Capacity;
        }

        public float GetTubeX(int tubeId)
        {
            return Tube(tubeId).X;
        }

        public float GetTubeY(int tubeId)
        {
            return Tube(tubeId).Y;
        }

        public float GetShelfX(int index)
        {
            return RequireBoard().Shelves[index].X;
        }

        public float GetShelfY(int index)
        {
            return RequireBoard().Shelves[index].Y;
        }

        public int GetCount(int tubeId)
        {
            return Tube(tubeId).Count;
        }

        public Pal GetPal(int tubeId, int slot)
        {
            TubeModel tube = Tube(tubeId);
            Pal pal = tube.PeekAt(slot);
            if (pal.IsHidden || tube.IsCovered)
            {
                return new Pal(pal.PalId, PalColor.Hidden, true);
            }

            return pal;
        }

        public bool IsLocked(int tubeId)
        {
            return Tube(tubeId).IsLocked;
        }

        public bool IsCovered(int tubeId)
        {
            return Tube(tubeId).IsCovered;
        }

        public bool IsClosed(int tubeId)
        {
            return Tube(tubeId).IsClosed;
        }

        public PalColor GetBoundColor(int tubeId)
        {
            return Tube(tubeId).BoundColor;
        }

        public PalColor GetCoverColor(int tubeId)
        {
            return Tube(tubeId).CoverColor;
        }

        public int GetGiverRemaining(int tubeId)
        {
            return Tube(tubeId).GiverRemaining;
        }

        private TubeModel Tube(int tubeId)
        {
            return RequireBoard().GetTube(tubeId);
        }

        private BoardModel RequireBoard()
        {
            if (m_Board == null)
            {
                throw new InvalidOperationException("No level has been started");
            }

            return m_Board;
        }
    }
}
