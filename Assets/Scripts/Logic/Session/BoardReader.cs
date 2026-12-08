using System;
using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Session
{
    // Proxy: one stable reader across restarts, pointed at the current board by the session.
    public sealed class BoardReader : IBoardReader
    {
        private BoardModel m_Board;
        private LevelData m_Level;

        internal BoardReader()
        {
        }

        public int TubeCount => m_Board == null ? 0 : m_Board.TubeCount;
        public int ShelfCount => m_Level == null ? 0 : m_Level.Shelves.Count;

        // Positions come from the level; the model only holds what changes during play.
        internal void Attach(BoardModel board, LevelData level)
        {
            m_Board = board ?? throw new ArgumentNullException(nameof(board));
            m_Level = level ?? throw new ArgumentNullException(nameof(level));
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
            RequireBoard().GetTube(tubeId);
            return IsExtraTube(tubeId) ? m_Level.ExtraTubeSpotX : m_Level.Tubes[tubeId].X;
        }

        public float GetTubeY(int tubeId)
        {
            RequireBoard().GetTube(tubeId);
            return IsExtraTube(tubeId) ? m_Level.ExtraTubeSpotY : m_Level.Tubes[tubeId].Y;
        }

        public float GetShelfX(int index)
        {
            RequireBoard();
            return m_Level.Shelves[index].X;
        }

        public float GetShelfY(int index)
        {
            RequireBoard();
            return m_Level.Shelves[index].Y;
        }

        public float GetShelfWidth(int index)
        {
            RequireBoard();
            return m_Level.Shelves[index].Width;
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

        // The extra tube is the one tube past the authored ones.
        private bool IsExtraTube(int tubeId)
        {
            return tubeId >= m_Level.Tubes.Count;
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
