using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;

namespace GhostPalsSort.Logic.Tests.Support
{
    internal static class TestBoards
    {
        public static BoardModel Build(string dsl)
        {
            return LevelBuilder.Build(LevelDataFactory.Parse(dsl));
        }

        // The player's masked view of a board (hidden Pals and covered contents read as Hidden).
        public static IBoardReader Read(BoardModel board)
        {
            var reader = new BoardReader();
            reader.Attach(board);
            return reader;
        }
    }
}
