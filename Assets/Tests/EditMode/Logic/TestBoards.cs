using System;
using GhostPalsSort.Logic.Model;
using GhostPalsSort.Logic.Session;
using GhostPalsSort.Tests.Support;

namespace GhostPalsSort.Logic.Tests
{
    internal static class TestBoards
    {
        public static BoardModel Build(string dsl)
        {
            return LevelBuilder.Build(LevelDataFactory.Parse(dsl));
        }

        // The player's masked view of a board (hidden Pals and covered contents read as Hidden). Reads Pals only: the
        // attached level has no tubes, so positions are not meaningful here; attach the real LevelData to test layout.
        public static IBoardReader Read(BoardModel board)
        {
            var reader = new BoardReader();
            reader.Attach(board, new LevelData("test", board.ExtraTubeCapacity, Array.Empty<TubeData>(), 0f, 0f));
            return reader;
        }
    }
}
