using GhostPalsSort.Logic.Model;

namespace GhostPalsSort.Logic.Solving
{
    // One depth of the search: a board copy plus its candidate moves, best score first.
    internal sealed class SolverFrame
    {
        private readonly int[] m_Src;
        private readonly int[] m_Dst;
        private readonly int[] m_Score;

        public SolverFrame(BoardModel board)
        {
            Board = board;
            int capacity = board.TubeCount * board.TubeCount;
            m_Src = new int[capacity];
            m_Dst = new int[capacity];
            m_Score = new int[capacity];
        }

        public BoardModel Board { get; }
        public int Count { get; private set; }
        public int Next { get; private set; }
        public bool HasNext => Next < Count;

        // The move most recently returned by TakeNext: the edge from this frame to the next depth.
        public SolverMove Taken => new SolverMove(m_Src[Next - 1], m_Dst[Next - 1]);

        public void Clear()
        {
            Count = 0;
            Next = 0;
        }

        // Insertion keeps equal scores in generation order.
        public void Insert(int src, int dst, int score)
        {
            int position = Count;
            while (position > 0 && m_Score[position - 1] < score)
            {
                m_Src[position] = m_Src[position - 1];
                m_Dst[position] = m_Dst[position - 1];
                m_Score[position] = m_Score[position - 1];
                position--;
            }

            m_Src[position] = src;
            m_Dst[position] = dst;
            m_Score[position] = score;
            Count++;
        }

        public SolverMove TakeNext()
        {
            Next++;
            return Taken;
        }
    }
}
